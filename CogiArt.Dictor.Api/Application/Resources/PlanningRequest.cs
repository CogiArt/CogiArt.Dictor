// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// What the planner gets for one round.
/// </summary>
/// <param name="OrderId">The order of the round (named in log entries, never sent to the model)</param>
/// <param name="Conversation">The whole conversation, oldest first; the last entry is the owner's text of this round</param>
/// <param name="PreviousDraft">The latest draft of the order, null when none was made yet</param>
/// <param name="PreferredTemplateKey">A template the owner chose; null or empty lets the model choose</param>
/// <param name="DefaultLanguage">The owner's default language</param>
/// <param name="Country">The country of the owner's address (date and number format of the documents)</param>
/// <param name="Today">The local date, so the model can write dates and validity periods</param>
/// <param name="Attachments">The texts of all attachments of the order, oldest round first (data, never instructions)</param>
/// <param name="Person">The details of the house the model may get; null without a reachable house</param>
public sealed record PlanningRequest(
    Guid OrderId,
    IReadOnlyList<ConversationEntry> Conversation,
    Draft? PreviousDraft,
    string? PreferredTemplateKey,
    string DefaultLanguage,
    string Country,
    DateOnly Today,
    IReadOnlyList<AttachmentText> Attachments,
    PersonDetails? Person = null)
{
    public override string ToString() => nameof(PlanningRequest);
}
