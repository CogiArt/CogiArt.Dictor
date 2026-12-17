// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Adds the owner's next text to an order: runs the round with the whole conversation and the latest draft, and stores it as the next
/// round while the order is not released and still at the round that was read (else orderReleased or roundConflict; new files are
/// deleted then). A new draft supersedes the draft awaiting release so far in the same transaction; a question leaves it releasable.
/// </summary>
/// <param name="orders">Reads the order and its messages, stores the round</param>
/// <param name="drafts">Reads the latest draft</param>
/// <param name="rounds">Runs the round</param>
/// <param name="pipeline">Deletes the files of a draft that was not stored</param>
/// <param name="time">The time of the messages</param>
public sealed class ReviseOrderCommandHandler(
    IOrderRepository orders, IDraftRepository drafts, OrderRoundService rounds, DraftPipeline pipeline, TimeProvider time)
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

        var readRound = order.CurrentRound;
        var conversation = OrderRoundService.Conversation(await orders.ListMessagesAsync(order.Id, cancellationToken), request.Text);
        var previous = (await drafts.ListByOrderAsync(order.Id, cancellationToken)).LastOrDefault();
        var round = await rounds.RunAsync(order, conversation, previous, cancellationToken);
        if (!round.Succeeded)
        {
            return Outcome<OrderTurnResponse>.Fail(round.ErrorCode!, round.Reason);
        }

        var result = round.Value!;
        var messages = OrderTurns.Apply(order, result, request.Text, time.GetUtcNow().UtcDateTime);
        RoundAddResult added;
        try
        {
            added = await orders.TryAddRoundAsync(order, readRound, messages, result.Draft, cancellationToken);
        }
        catch
        {
            DeleteFiles(result);
            throw;
        }

        if (added != RoundAddResult.Added)
        {
            DeleteFiles(result);
            return Outcome<OrderTurnResponse>.Fail(added switch
            {
                RoundAddResult.UnknownOrder => ErrorCodes.NotFound,
                RoundAddResult.OrderReleased => ErrorCodes.OrderReleased,
                _ => ErrorCodes.RoundConflict,
            });
        }

        return Outcome<OrderTurnResponse>.Ok(OrderTurns.Response(order, readRound + 1, result));
    }

    private void DeleteFiles(RoundResult result)
    {
        if (result.Draft is { } built)
        {
            pipeline.DeleteFiles(built);
        }
    }
}
