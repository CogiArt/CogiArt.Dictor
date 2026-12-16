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
/// Creates an order: checks template and text, makes the first draft (files on disk first), then stores order, text and draft in one
/// save. When the save fails the files are deleted again. Nothing is stored when the draft cannot be made (for example noModel).
/// </summary>
/// <param name="orders">Stores the order</param>
/// <param name="pipeline">Makes the draft</param>
/// <param name="time">The creation time</param>
public sealed class CreateOrderCommandHandler(IOrderRepository orders, DraftPipeline pipeline, TimeProvider time)
    : IRequestHandler<CreateOrderCommand, Outcome<DraftResponse>>
{
    private const int FirstRound = 1;

    public async Task<Outcome<DraftResponse>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (!TemplateCatalog.IsKnown(request.TemplateKey))
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.UnknownTemplate);
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.EmptyText);
        }

        var nowUtc = time.GetUtcNow().UtcDateTime;
        var fields = request.Fields;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CreatedUtc = nowUtc,
            TemplateKey = request.TemplateKey,
            Subject = fields.Subject,
            Sender = fields.Sender,
            Recipient = fields.Recipient,
            Place = fields.Place,
            Salutation = fields.Salutation,
            Closing = fields.Closing,
            Signature = fields.Signature,
            UseModel = request.UseModel,
            State = OrderState.Open,
            CurrentRound = FirstRound,
        };

        var built = await pipeline.BuildAsync(new CompositionRequest(order, [request.Text], null), cancellationToken);
        if (!built.Succeeded)
        {
            return Outcome<DraftResponse>.Fail(built.ErrorCode!, built.Reason);
        }

        var draft = built.Value!;
        var message = new OrderMessage { Id = Guid.NewGuid(), OrderId = order.Id, Round = FirstRound, Text = request.Text, CreatedUtc = nowUtc };
        try
        {
            await orders.AddAsync(order, message, draft, cancellationToken);
        }
        catch
        {
            pipeline.DeleteFiles(draft);
            throw;
        }

        return Outcome<DraftResponse>.Ok(OrderResponses.ToDraft(draft.Draft, draft.Files.Single(file => file.Kind == DraftFileKind.Docx), null));
    }
}
