// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Creates a free order: checks text, template and attachments (read in memory), runs the first round, then writes the attachment
/// files and stores order, messages, attachments and draft in one save; when the save fails all new files are deleted again. Nothing
/// is stored when the round fails (noModel, modelFailed) or an attachment is refused. A verbatim order needs a template that allows
/// verbatim text (else unknownTemplate) and takes no attachments (attachmentsNeedModel); a template key of a model order must be known.
/// An order an external AI tool sent is stored only while the tool's token is still active, checked right before the save; a revoked
/// token gives tokenRevoked and the new files are deleted.
/// </summary>
/// <param name="orders">Stores the order</param>
/// <param name="rounds">Runs the round</param>
/// <param name="attachments">Reads, stores and deletes the attachments</param>
/// <param name="pipeline">Deletes the files of a draft that was not stored</param>
/// <param name="time">The creation time</param>
/// <param name="origins">Checks the token of an order a tool sent</param>
public sealed class CreateOrderCommandHandler(
    IOrderRepository orders,
    OrderRoundService rounds,
    AttachmentIntake attachments,
    DraftPipeline pipeline,
    TimeProvider time,
    ToolOriginCheck origins)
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

        if (request.Verbatim && request.Attachments.Count > 0)
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.AttachmentsNeedModel);
        }

        var read = await attachments.ReadAsync(request.Attachments, cancellationToken);
        if (!read.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(read.ErrorCode!, read.Reason);
        }

        var pending = read.Value!;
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

        var round = await rounds.RunAsync(
            order,
            OrderRoundService.Conversation([], request.Text),
            null,
            OrderRoundService.AttachmentTexts([], FirstRound, pending),
            cancellationToken);
        if (!round.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(round.ErrorCode!, round.Reason);
        }

        var result = round.Value!;
        var messages = OrderTurns.Apply(order, result, request.Text, request.Via, nowUtc);
        try
        {
            if (!await origins.IsStillAllowedAsync(request.Via, cancellationToken))
            {
                DeleteFiles(result, pending);
                return Outcome<OrderTurnResponse>.Fail(ErrorCodes.TokenRevoked);
            }

            await attachments.StoreAsync(pending, cancellationToken);
            await orders.AddAsync(order, messages, pending.Select(item => item.Attachment).ToList(), result.Draft, cancellationToken);
        }
        catch
        {
            DeleteFiles(result, pending);
            throw;
        }

        return Outcome<OrderTurnResponse>.Ok(OrderTurns.Response(order, FirstRound, result, pending));
    }

    private void DeleteFiles(RoundResult result, IReadOnlyList<PendingAttachment> pending)
    {
        attachments.Delete(pending);
        if (result.Draft is { } built)
        {
            pipeline.DeleteFiles(built);
        }
    }
}
