// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Runs one round of an order: a verbatim order takes the owner's last text as the body of its template; any other order asks the
/// planner (the model), which answers a question or a draft plan. A draft plan is made into a draft with its files on disk. Nothing
/// is written to the database here.
/// </summary>
/// <param name="planner">Plans a round with the model</param>
/// <param name="profiles">Reads the owner's details</param>
/// <param name="pipeline">Makes the draft</param>
/// <param name="time">The local date told to the model</param>
/// <param name="logger">Records a failed model call (kind only)</param>
public sealed class OrderRoundService(
    IOrderPlanner planner,
    IOwnerProfileRepository profiles,
    DraftPipeline pipeline,
    TimeProvider time,
    ILogger<OrderRoundService> logger)
{
    /// <param name="order">The order (its verbatim flag and template)</param>
    /// <param name="conversation">The whole conversation, the owner's text of this round last</param>
    /// <param name="previousDraft">The latest draft of the order, null when none exists</param>
    /// <returns>The question or the draft; noModel when the order needs the model and none is configured; modelFailed (with the
    /// failure kind as reason) when the call failed or its answer stayed invalid</returns>
    public async Task<Outcome<RoundResult>> RunAsync(
        Order order, IReadOnlyList<ConversationEntry> conversation, Draft? previousDraft, CancellationToken cancellationToken)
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
                        conversation,
                        previousDraft,
                        string.IsNullOrEmpty(order.TemplateKey) ? null : order.TemplateKey,
                        profile.Language,
                        DateOnly.FromDateTime(time.GetLocalNow().DateTime)),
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

        return Outcome<RoundResult>.Ok(new RoundResult(null, await pipeline.BuildAsync(plan.Draft!, profile, cancellationToken)));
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
}
