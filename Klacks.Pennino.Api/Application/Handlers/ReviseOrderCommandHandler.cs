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
/// Adds a round to an open order: applies the changed letter fields, makes the new draft from all texts and the previous draft, and
/// stores it as the next round while the order is still open and at the round that was read (else orderReleased or roundConflict;
/// the new files are deleted then). The draft awaiting release so far becomes superseded in the same transaction.
/// </summary>
/// <param name="orders">Reads the order and its texts, stores the round</param>
/// <param name="drafts">Reads the previous draft</param>
/// <param name="pipeline">Makes the draft</param>
/// <param name="time">The time of the text</param>
public sealed class ReviseOrderCommandHandler(IOrderRepository orders, IDraftRepository drafts, DraftPipeline pipeline, TimeProvider time)
    : IRequestHandler<ReviseOrderCommand, Outcome<DraftResponse>>
{
    public async Task<Outcome<DraftResponse>> Handle(ReviseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotFound);
        }

        if (order.State == OrderState.Released)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.OrderReleased);
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.EmptyText);
        }

        var readRound = order.CurrentRound;
        Apply(order, request);
        var texts = (await orders.ListMessagesAsync(order.Id, cancellationToken)).Select(message => message.Text).Append(request.Text).ToList();
        var previous = (await drafts.ListByOrderAsync(order.Id, cancellationToken)).LastOrDefault();

        var built = await pipeline.BuildAsync(new CompositionRequest(order, texts, previous), cancellationToken);
        if (!built.Succeeded)
        {
            return Outcome<DraftResponse>.Fail(built.ErrorCode!, built.Reason);
        }

        var draft = built.Value!;
        var message = new OrderMessage { Id = Guid.NewGuid(), OrderId = order.Id, Text = request.Text, CreatedUtc = time.GetUtcNow().UtcDateTime };
        RoundAddResult result;
        try
        {
            result = await orders.TryAddRoundAsync(order, readRound, message, draft, cancellationToken);
        }
        catch
        {
            pipeline.DeleteFiles(draft);
            throw;
        }

        if (result != RoundAddResult.Added)
        {
            pipeline.DeleteFiles(draft);
            return Outcome<DraftResponse>.Fail(result switch
            {
                RoundAddResult.UnknownOrder => ErrorCodes.NotFound,
                RoundAddResult.OrderReleased => ErrorCodes.OrderReleased,
                _ => ErrorCodes.RoundConflict,
            });
        }

        return Outcome<DraftResponse>.Ok(OrderResponses.ToDraft(draft.Draft, draft.Files.Single(file => file.Kind == DraftFileKind.Docx), null));
    }

    private static void Apply(Order order, ReviseOrderCommand request)
    {
        order.Subject = request.Subject ?? order.Subject;
        order.Sender = request.Sender ?? order.Sender;
        order.Recipient = request.Recipient ?? order.Recipient;
        order.Place = request.Place ?? order.Place;
        order.Salutation = request.Salutation ?? order.Salutation;
        order.Closing = request.Closing ?? order.Closing;
        order.Signature = request.Signature ?? order.Signature;
        order.UseModel = request.UseModel ?? order.UseModel;
    }
}
