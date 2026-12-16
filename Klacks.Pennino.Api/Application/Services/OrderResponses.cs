// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Maps orders, drafts and filings to the answers of the API.
/// </summary>
public static class OrderResponses
{
    /// <param name="draft">The draft</param>
    /// <param name="document">Its Word file</param>
    /// <param name="filingId">Its filing after the release; null before</param>
    public static DraftResponse ToDraft(Draft draft, DraftFile document, Guid? filingId) =>
        new(
            draft.Id,
            draft.OrderId,
            draft.Round,
            draft.State,
            draft.CreatedUtc,
            draft.ComposedBy,
            draft.ComposeWarning,
            draft.Subject,
            draft.Salutation,
            draft.Closing,
            draft.Body,
            document.Sha256,
            document.SizeBytes,
            draft.PreviewAvailable,
            filingId);

    public static DraftSummaryResponse ToSummary(Draft draft) =>
        new(draft.Id, draft.Round, draft.State, draft.CreatedUtc, draft.PreviewAvailable);

    public static OrderSummaryResponse ToSummary(Order order, Draft? latest) =>
        new(
            order.Id,
            order.CreatedUtc,
            order.Subject,
            order.TemplateKey,
            order.UseModel,
            order.State,
            order.CurrentRound,
            latest is null ? null : ToSummary(latest));

    public static OrderDetailResponse ToDetail(Order order, IEnumerable<OrderMessage> messages, IEnumerable<Draft> drafts) =>
        new(
            order.Id,
            order.CreatedUtc,
            order.TemplateKey,
            order.Subject,
            order.Sender,
            order.Recipient,
            order.Place,
            order.Salutation,
            order.Closing,
            order.Signature,
            order.UseModel,
            order.State,
            order.CurrentRound,
            messages.Select(message => new OrderMessageResponse(message.Round, message.Text, message.CreatedUtc)).ToList(),
            drafts.Select(ToSummary).ToList());

    public static FilingResponse ToFiling(FilingView view) =>
        new(
            view.Filing.Id,
            view.Filing.DraftId,
            view.OrderId,
            view.Subject,
            view.Filing.FileName,
            view.Filing.Sha256,
            view.Filing.SizeBytes,
            view.Filing.FiledUtc);
}
