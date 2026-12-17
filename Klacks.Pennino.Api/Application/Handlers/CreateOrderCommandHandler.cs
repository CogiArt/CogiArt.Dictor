// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Creates a free order: checks text and template, runs the first round (files on disk first), then stores order, messages and draft
/// in one save; when the save fails the files are deleted again. Nothing is stored when the round fails (noModel, modelFailed).
/// A verbatim order needs a template that allows verbatim text (else unknownTemplate); a template key of a model order must be known.
/// </summary>
/// <param name="orders">Stores the order</param>
/// <param name="rounds">Runs the round</param>
/// <param name="pipeline">Deletes the files of a draft that was not stored</param>
/// <param name="time">The creation time</param>
public sealed class CreateOrderCommandHandler(IOrderRepository orders, OrderRoundService rounds, DraftPipeline pipeline, TimeProvider time)
    : IRequestHandler<CreateOrderCommand, Outcome<OrderTurnResponse>>
{
    private const int FirstRound = 1;

    public async Task<Outcome<OrderTurnResponse>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.EmptyText);
        }

        var template = TemplateCatalog.Find(request.TemplateKey);
        var templateGiven = !string.IsNullOrEmpty(request.TemplateKey);
        if ((request.Verbatim && template is not { VerbatimAllowed: true }) || (templateGiven && template is null))
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.UnknownTemplate);
        }

        var nowUtc = time.GetUtcNow().UtcDateTime;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CreatedUtc = nowUtc,
            TemplateKey = template?.Key ?? string.Empty,
            Subject = OrderTitle.From(request.Text),
            Verbatim = request.Verbatim,
            State = OrderState.Open,
            CurrentRound = FirstRound,
        };

        var round = await rounds.RunAsync(order, OrderRoundService.Conversation([], request.Text), null, cancellationToken);
        if (!round.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(round.ErrorCode!, round.Reason);
        }

        var result = round.Value!;
        var messages = OrderTurns.Apply(order, result, request.Text, nowUtc);
        try
        {
            await orders.AddAsync(order, messages, result.Draft, cancellationToken);
        }
        catch
        {
            if (result.Draft is { } built)
            {
                pipeline.DeleteFiles(built);
            }

            throw;
        }

        return Outcome<OrderTurnResponse>.Ok(OrderTurns.Response(order, FirstRound, result));
    }
}
