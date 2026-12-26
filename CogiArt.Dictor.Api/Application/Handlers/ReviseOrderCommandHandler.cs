// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Confirm;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Adds the owner's next text to an order: reads the attached files in memory (a verbatim order takes none: attachmentsNeedModel), runs
/// the round with the whole conversation, the latest draft and the texts of all attachments of the order, writes the new attachment
/// files and stores the round as the next one while the order is not released and still at the round that was read (else
/// orderReleased or roundConflict; new files are deleted then). The latest draft must also still be as it was read (same content,
/// state and insertedValues mark): when the owner filled in placeholders or discarded it while the model wrote, the round is not stored
/// and answers roundConflict, so a round never overwrites values the owner typed in meanwhile. A new draft supersedes the draft
/// awaiting release so far in the same transaction, and its files are deleted from disk after the commit
/// (<see cref="DroppedDraftFiles"/>); a question leaves it releasable.
/// A round an external AI tool sent is refused with foreignOrder before anything is read or sent when the order was not created with
/// that tool's token.
/// A round an external AI tool sent is stored only while the tool's token is still active, checked right before the save; a revoked
/// token gives tokenRevoked, the new files are deleted and the draft awaiting release stays as it is, files included.
/// When the latest draft (any state, because that is the draft the model gets) holds values the owner typed in for placeholders, a
/// round a tool sent is refused with insertedValues before anything is read or sent, and the owner's own round of a model order needs
/// ConfirmInsertedValues (else insertedValuesConfirm); the new draft then keeps the mark. Where the command needs the given consent, it
/// is used up right before the model is asked and has to stand for exactly the draft the model gets (else insertedValuesConfirm).
/// </summary>
/// <param name="orders">Reads the order and its messages, stores the round</param>
/// <param name="drafts">Reads the latest draft</param>
/// <param name="rounds">Runs the round</param>
/// <param name="attachments">Reads, stores and deletes the attachments</param>
/// <param name="pipeline">Deletes the files of a draft that was not stored</param>
/// <param name="time">The time of the messages</param>
/// <param name="dropped">Deletes the files of superseded drafts</param>
/// <param name="origins">Checks the token of a round a tool sent</param>
/// <param name="consents">The consents the owner gave in the confirmation</param>
public sealed class ReviseOrderCommandHandler(
    IOrderRepository orders,
    IDraftRepository drafts,
    OrderRoundService rounds,
    AttachmentIntake attachments,
    DraftPipeline pipeline,
    TimeProvider time,
    DroppedDraftFiles dropped,
    ToolOriginCheck origins,
    InsertedValuesConsents consents)
    : IRequestHandler<ReviseOrderCommand, Outcome<OrderTurnResponse>>
{
    public async Task<Outcome<OrderTurnResponse>> Handle(ReviseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.NotFound);
        }

        if (order.State == OrderState.Released)
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.OrderReleased);
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.EmptyText);
        }

        if (order.Verbatim && request.Attachments.Count > 0)
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.AttachmentsNeedModel);
        }

        var history = await orders.ListMessagesAsync(order.Id, cancellationToken);
        if (request.Via is { } tool && !OrderCreator.IsToken(history, tool.TokenId))
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.ForeignOrder, ErrorReasons.ForeignOrder);
        }

        var previous = (await drafts.ListByOrderAsync(order.Id, cancellationToken)).LastOrDefault();
        if (previous is { InsertedValues: true })
        {
            if (request.Via is not null)
            {
                return Outcome<OrderTurnResponse>.Fail(ErrorCodes.InsertedValues, ErrorReasons.InsertedValues);
            }

            if (!order.Verbatim && !request.ConfirmInsertedValues)
            {
                return Outcome<OrderTurnResponse>.Fail(ErrorCodes.InsertedValuesConfirm);
            }
        }

        var read = await attachments.ReadAsync(request.Attachments, cancellationToken);
        if (!read.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(read.ErrorCode!, read.Reason);
        }

        if (request.NeedsGivenConsent && (previous is null || !consents.TryTake(order.Id, DraftVersion.Of(previous))))
        {
            return Outcome<OrderTurnResponse>.Fail(ErrorCodes.InsertedValuesConfirm);
        }

        var pending = read.Value!;
        var readRound = order.CurrentRound;
        var conversation = OrderRoundService.Conversation(history, request.Text);
        var texts = OrderRoundService.AttachmentTexts(
            await orders.ListAttachmentsAsync(order.Id, cancellationToken), readRound + 1, pending);
        var round = await rounds.RunAsync(order, conversation, previous, texts, cancellationToken);
        if (!round.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(round.ErrorCode!, round.Reason);
        }

        var result = round.Value!;
        if (result.Draft is { } carried && previous is { InsertedValues: true })
        {
            carried.Draft.InsertedValues = true;
        }

        var messages = OrderTurns.Apply(order, result, request.Text, request.Via, time.GetUtcNow().UtcDateTime);
        RoundAddResult added;
        try
        {
            if (!await origins.IsStillAllowedAsync(request.Via, cancellationToken))
            {
                DeleteFiles(result, pending);
                return Outcome<OrderTurnResponse>.Fail(ErrorCodes.TokenRevoked);
            }

            await attachments.StoreAsync(pending, cancellationToken);
            added = await orders.TryAddRoundAsync(
                order, readRound, previous, messages, pending.Select(item => item.Attachment).ToList(), result.Draft, cancellationToken);
        }
        catch
        {
            DeleteFiles(result, pending);
            throw;
        }

        if (added != RoundAddResult.Added)
        {
            DeleteFiles(result, pending);
            return Outcome<OrderTurnResponse>.Fail(added switch
            {
                RoundAddResult.UnknownOrder => ErrorCodes.NotFound,
                RoundAddResult.OrderReleased => ErrorCodes.OrderReleased,
                _ => ErrorCodes.RoundConflict,
            });
        }

        if (result.Draft is not null)
        {
            await dropped.DeleteAsync(order.Id, cancellationToken);
        }

        return Outcome<OrderTurnResponse>.Ok(OrderTurns.Response(order, readRound + 1, result, pending));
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
