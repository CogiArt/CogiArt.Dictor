// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Runs one round of an order: a verbatim order takes the owner's last text as the body of its template; any other order asks the
/// planner (the model), which answers a question or a draft plan. A draft plan is made into a draft with its files on disk. Nothing
/// is written to the database here.
/// </summary>
/// <param name="planner">Plans a round with the model</param>
/// <param name="profiles">Reads the owner's details</param>
/// <param name="pipeline">Makes the draft</param>
/// <param name="house">Gives the details of the house the model may get</param>
/// <param name="time">The local date told to the model</param>
/// <param name="logger">Records a failed model call (kind only)</param>
/// <param name="running">Counts the rounds that run right now, for the shell's question before it quits</param>
public sealed class OrderRoundService(
    IOrderPlanner planner,
    IOwnerProfileRepository profiles,
    DraftPipeline pipeline,
    OwnerHouseDetails house,
    TimeProvider time,
    ILogger<OrderRoundService> logger,
    RunningRounds running)
{
    /// <param name="order">The order (its verbatim flag and template)</param>
    /// <param name="conversation">The whole conversation, the owner's text of this round last</param>
    /// <param name="previousDraft">The latest draft of the order, null when none exists</param>
    /// <param name="attachments">The texts of all attachments of the order including this round's (only a model order has any)</param>
    /// <returns>The question or the draft; noModel when the order needs the model and none is configured; modelFailed (with the
    /// failure kind as reason) when the call failed or its answer stayed invalid; senderUnavailable when the draft before carried
    /// details of the house that cannot be had now</returns>
    public async Task<Outcome<RoundResult>> RunAsync(
        Order order,
        IReadOnlyList<ConversationEntry> conversation,
        Draft? previousDraft,
        IReadOnlyList<AttachmentText> attachments,
        CancellationToken cancellationToken)
    {
        running.Begin();
        try
        {
            return await RunRoundAsync(order, conversation, previousDraft, attachments, cancellationToken);
        }
        finally
        {
            running.End();
        }
    }

    private async Task<Outcome<RoundResult>> RunRoundAsync(
        Order order,
        IReadOnlyList<ConversationEntry> conversation,
        Draft? previousDraft,
        IReadOnlyList<AttachmentText> attachments,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.GetAsync(cancellationToken);
        OrderPlan plan;
        if (order.Verbatim)
        {
            plan = OrderPlan.Make(VerbatimPlans.Build(order.TemplateKey, conversation[^1].Text, profile.Language));
        }
        else
        {
            try
            {
                plan = await planner.PlanAsync(
                    new PlanningRequest(
                        order.Id,
                        conversation,
                        previousDraft,
                        string.IsNullOrEmpty(order.TemplateKey) ? null : order.TemplateKey,
                        profile.Language,
                        profile.Country,
                        DateOnly.FromDateTime(time.GetLocalNow().DateTime),
                        attachments,
                        await house.PersonAsync(cancellationToken)),
                    cancellationToken);
            }
            catch (ModelNotConfiguredException)
            {
                return Outcome<RoundResult>.Fail(ErrorCodes.NoModel);
            }
            catch (ModelCallFailedException exception)
            {
                logger.LogWarning("The planning call of an order failed: {Kind}", exception.Kind);
                return Outcome<RoundResult>.Fail(ErrorCodes.ModelFailed, exception.Kind.ToString());
            }
        }

        if (plan.Question is { } question)
        {
            return Outcome<RoundResult>.Ok(new RoundResult(question, null));
        }

        try
        {
            return Outcome<RoundResult>.Ok(
                new RoundResult(null, await pipeline.BuildAsync(plan.Draft!, profile, previousDraft, cancellationToken)));
        }
        catch (SenderUnavailableException)
        {
            return Outcome<RoundResult>.Fail(ErrorCodes.SenderUnavailable);
        }
    }

    /// <param name="messages">The stored messages of an order</param>
    /// <param name="currentText">The owner's text of this round</param>
    public static IReadOnlyList<ConversationEntry> Conversation(IEnumerable<OrderMessage> messages, string currentText) =>
        messages
            .OrderBy(message => message.Round)
            .ThenBy(message => message.Author)
            .Select(message => new ConversationEntry(message.Author, message.Text))
            .Append(new ConversationEntry(MessageAuthor.Owner, currentText))
            .ToList();

    /// <param name="stored">The stored attachments of the order</param>
    /// <param name="round">The round of the new attachments</param>
    /// <param name="pending">The attachments of this round, not stored yet</param>
    public static IReadOnlyList<AttachmentText> AttachmentTexts(
        IEnumerable<OrderAttachment> stored, int round, IEnumerable<PendingAttachment> pending) =>
        stored
            .OrderBy(attachment => attachment.Round)
            .ThenBy(attachment => attachment.Position)
            .Select(attachment => new AttachmentText(attachment.Round, attachment.FileName, attachment.Text, attachment.Truncated))
            .Concat(pending.Select(item =>
                new AttachmentText(round, item.Attachment.FileName, item.Attachment.Text, item.Attachment.Truncated)))
            .ToList();
}
