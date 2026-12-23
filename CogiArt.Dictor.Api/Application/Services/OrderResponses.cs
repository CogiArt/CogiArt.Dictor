// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Maps orders, drafts and filings to the answers of the API, with the origin marker of owner texts an external AI tool wrote. A discarded or superseded draft has no preview any more (its files
/// are deleted).
/// </summary>
public static class OrderResponses
{
    /// <param name="draft">The draft</param>
    /// <param name="document">Its primary file (Word or Markdown)</param>
    /// <param name="filingId">Its filing after the release; null before</param>
    public static DraftResponse ToDraft(Draft draft, DraftFile document, Guid? filingId)
    {
        var fields = DraftFieldsJson.Read(draft.FieldsJson);
        return new DraftResponse(
            draft.Id,
            draft.OrderId,
            draft.Round,
            draft.State,
            draft.CreatedUtc,
            draft.ComposedBy,
            draft.TemplateKey,
            draft.Format,
            draft.Subject,
            fields,
            draft.Body,
            document.Sha256,
            document.SizeBytes,
            HasPreview(draft),
            filingId,
            DraftPlaceholders.Find(draft.Subject, fields, draft.Body),
            draft.InsertedValues);
    }

    public static DraftSummaryResponse ToSummary(Draft draft) =>
        new(draft.Id, draft.Round, draft.State, draft.CreatedUtc, draft.TemplateKey, draft.Format, HasPreview(draft), draft.InsertedValues);

    /// <param name="order">The order</param>
    /// <param name="latest">Its latest draft; null when none exists</param>
    /// <param name="opening">The owner's first text; null when not loaded</param>
    /// <param name="pendingQuestion">Dictor's question of the current round while the order awaits an answer; null otherwise</param>
    public static OrderSummaryResponse ToSummary(Order order, Draft? latest, OrderMessage? opening, string? pendingQuestion) =>
        new(
            order.Id,
            order.CreatedUtc,
            order.Subject,
            order.Verbatim,
            order.State,
            order.CurrentRound,
            latest is null ? null : ToSummary(latest),
            opening is null ? null : Origin(opening),
            pendingQuestion,
            latest is null ? null : DraftExcerpt.From(latest.Body));

    /// <param name="message">An owner message</param>
    public static ToolOriginResponse? Origin(OrderMessage message) =>
        message.ViaTokenId is null ? null : new ToolOriginResponse(message.ViaTokenLabel ?? string.Empty, message.ViaTokenSuffix ?? string.Empty);

    public static AttachmentResponse ToAttachment(OrderAttachment attachment) =>
        new(attachment.Id, attachment.FileName, attachment.Kind, attachment.SizeBytes, attachment.Truncated);

    public static OrderDetailResponse ToDetail(
        Order order, IEnumerable<OrderMessage> messages, IReadOnlyList<OrderAttachment> attachments, IEnumerable<Draft> drafts) =>
        new(
            order.Id,
            order.CreatedUtc,
            order.Subject,
            order.TemplateKey,
            order.Verbatim,
            order.State,
            order.CurrentRound,
            messages.Select(message => new OrderMessageResponse(
                    message.Round,
                    message.Author,
                    message.Text,
                    message.CreatedUtc,
                    message.Author == MessageAuthor.Owner
                        ? attachments.Where(attachment => attachment.Round == message.Round).Select(ToAttachment).ToList()
                        : [],
                    Origin(message)))
                .ToList(),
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
            view.Filing.FiledUtc,
            view.TemplateKey,
            view.Format,
            DraftExcerpt.From(view.Body));

    private static bool HasPreview(Draft draft) =>
        draft.PreviewAvailable && draft.State is not (DraftState.Discarded or DraftState.Superseded);
}
