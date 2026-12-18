// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// Turns Pennino's answers into what an MCP tool sees: orders, messages, drafts and turns as JSON in camelCase with enums as names. A
/// draft is text only (Markdown body, fields without empty members; an Excel draft has its sheets in the fields; a PowerPoint draft has
/// a plain-text outline of its slides built by <see cref="SlideOutline"/> as body and its fields without the slides), cut at
/// <see cref="McpDefaults.MaxBodyChars"/>; it never carries the SHA-256 of its file, its size, its filing or its preview, so a tool sees
/// nothing that belongs to a release. Every draft carries <c>openPlaceholders</c>, the number of distinct Distill placeholders still
/// open in its whole text (counted before any cut), so the calling tool can tell the person to fill them in, and <c>insertedValues</c>,
/// true when the person typed in values for placeholders in Pennino. Rule "names last": real values never leave over MCP. A draft with
/// insertedValues carries only its metadata, the open placeholder count and the fixed notice
/// <see cref="McpServerTexts.InsertedValuesNotice"/>, never subject, fields or body; once an order has such a draft, its subject is
/// left out, and so is every message of a later round, the owner's (a verbatim revision is the document text itself) and Pennino's
/// (the model may have seen the values), text and attachment names alike; the list leaves out subject and open question of an order
/// whose latest draft has the mark (the mark is carried to every later draft, so the latest one tells). A message is cut at <see cref="McpDefaults.MaxMessageChars"/>, only the newest
/// <see cref="McpDefaults.MaxMessages"/> messages are shown, and of attachments only the file names.
/// </summary>
public static class McpViews
{
    public const string StatusDone = "done";
    public const string StatusWorking = "working";

    private const string AttachmentNamesKey = "attachmentNames";
    private const string AuthorKey = "author";
    private const string BodyKey = "body";
    private const string CreatedUtcKey = "createdUtc";
    private const string CurrentRoundKey = "currentRound";
    private const string DraftKey = "draft";
    private const string DraftIdKey = "draftId";
    private const string FieldsKey = "fields";
    private const string FormatKey = "format";
    private const string InsertedValuesKey = "insertedValues";
    private const string JobIdKey = "jobId";
    private const string LatestDraftKey = "latestDraft";
    private const string MessagesKey = "messages";
    private const string MessagesOmittedKey = "messagesOmitted";
    private const string NoticeKey = "notice";
    private const string OpenPlaceholdersKey = "openPlaceholders";
    private const string OrderIdKey = "orderId";
    private const string PendingQuestionKey = "pendingQuestion";
    private const string QuestionKey = "question";
    private const string RetryAfterSecondsKey = "retryAfterSeconds";
    private const string RoundKey = "round";
    private const string StateKey = "state";
    private const string StatusKey = "status";
    private const string SubjectKey = "subject";
    private const string TemplateKeyKey = "templateKey";
    private const string TextKey = "text";
    private const string TruncatedKey = "truncated";
    private const string TurnKey = "turn";
    private const string VerbatimKey = "verbatim";
    private const string ViaToolKey = "viaTool";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static JsonObject Done(OrderTurnResponse turn) => new()
    {
        [StatusKey] = StatusDone,
        [TurnKey] = new JsonObject
        {
            [OrderIdKey] = turn.OrderId,
            [StateKey] = turn.State.ToString(),
            [RoundKey] = turn.Round,
            [QuestionKey] = turn.Question,
            [DraftKey] = turn.Draft is null ? null : Draft(turn.Draft),
        },
    };

    /// <param name="jobId">The job that still runs</param>
    public static JsonObject Working(Guid jobId) => new()
    {
        [StatusKey] = StatusWorking,
        [JobIdKey] = jobId,
        [RetryAfterSecondsKey] = McpDefaults.RetryAfterSeconds,
    };

    public static JsonObject Summary(OrderSummaryResponse order)
    {
        var inserted = order.LatestDraft is { InsertedValues: true };
        return new JsonObject
        {
            [OrderIdKey] = order.Id,
            [SubjectKey] = inserted ? null : order.Subject,
            [StateKey] = order.State.ToString(),
            [CurrentRoundKey] = order.CurrentRound,
            [CreatedUtcKey] = order.CreatedUtc,
            [ViaToolKey] = order.ViaTool?.Label,
            [PendingQuestionKey] = inserted ? null : order.PendingQuestion,
            [InsertedValuesKey] = inserted,
            [LatestDraftKey] = order.LatestDraft is not { } latest
                ? null
                : new JsonObject
                {
                    [DraftIdKey] = latest.Id,
                    [RoundKey] = latest.Round,
                    [StateKey] = latest.State.ToString(),
                    [TemplateKeyKey] = latest.TemplateKey,
                    [FormatKey] = latest.Format.ToString(),
                    [CreatedUtcKey] = latest.CreatedUtc,
                    [InsertedValuesKey] = latest.InsertedValues,
                },
        };
    }

    /// <param name="order">The order with its conversation</param>
    /// <param name="draft">The draft to show; null when the order has none</param>
    public static JsonObject Order(OrderDetailResponse order, DraftResponse? draft)
    {
        var insertedFrom = order.Drafts.Where(item => item.InsertedValues).Select(item => (int?)item.Round).Min();
        var shown = order.Messages.TakeLast(McpDefaults.MaxMessages)
            .Select(message => Message(message, insertedFrom))
            .ToArray<JsonNode?>();
        return new JsonObject
        {
            [OrderIdKey] = order.Id,
            [SubjectKey] = insertedFrom is null ? order.Subject : null,
            [InsertedValuesKey] = insertedFrom is not null,
            [StateKey] = order.State.ToString(),
            [VerbatimKey] = order.Verbatim,
            [CurrentRoundKey] = order.CurrentRound,
            [MessagesOmittedKey] = order.Messages.Count - shown.Length,
            [MessagesKey] = new JsonArray(shown),
            [DraftKey] = draft is null ? null : Draft(draft),
        };
    }

    private static JsonObject Message(OrderMessageResponse message, int? insertedFrom)
    {
        if (insertedFrom is { } from && message.Round > from)
        {
            return new JsonObject
            {
                [RoundKey] = message.Round,
                [AuthorKey] = message.Author.ToString(),
                [InsertedValuesKey] = true,
                [NoticeKey] = McpServerTexts.InsertedValuesNotice,
            };
        }

        var text = McpTextCut.AtParagraph(message.Text, McpDefaults.MaxMessageChars, out var truncated);
        var node = new JsonObject
        {
            [RoundKey] = message.Round,
            [AuthorKey] = message.Author.ToString(),
            [TextKey] = text,
            [TruncatedKey] = truncated,
            [ViaToolKey] = message.ViaTool?.Label,
        };
        if (message.Author == MessageAuthor.Owner)
        {
            node[AttachmentNamesKey] = new JsonArray(message.Attachments.Select(item => (JsonNode?)item.FileName).ToArray());
        }

        return node;
    }

    private static JsonObject Draft(DraftResponse draft)
    {
        if (draft.InsertedValues)
        {
            return new JsonObject
            {
                [DraftIdKey] = draft.Id,
                [RoundKey] = draft.Round,
                [StateKey] = draft.State.ToString(),
                [TemplateKeyKey] = draft.TemplateKey,
                [FormatKey] = draft.Format.ToString(),
                [CreatedUtcKey] = draft.CreatedUtc,
                [OpenPlaceholdersKey] = draft.Placeholders.Count,
                [InsertedValuesKey] = true,
                [NoticeKey] = McpServerTexts.InsertedValuesNotice,
            };
        }

        var isDeck = draft.Format == DraftFormat.Pptx && draft.Fields.Slides is not null;
        var text = isDeck ? SlideOutline.Write(draft.Fields.Slides!) : draft.Body;
        var fields = isDeck ? draft.Fields with { Slides = null } : draft.Fields;
        var body = McpTextCut.AtParagraph(text, McpDefaults.MaxBodyChars, out var truncated);
        return new JsonObject
        {
            [DraftIdKey] = draft.Id,
            [RoundKey] = draft.Round,
            [StateKey] = draft.State.ToString(),
            [TemplateKeyKey] = draft.TemplateKey,
            [FormatKey] = draft.Format.ToString(),
            [SubjectKey] = draft.Subject,
            [CreatedUtcKey] = draft.CreatedUtc,
            [FieldsKey] = JsonSerializer.SerializeToNode(fields, Options),
            [BodyKey] = body,
            [TruncatedKey] = truncated,
            [OpenPlaceholdersKey] = draft.Placeholders.Count,
            [InsertedValuesKey] = draft.InsertedValues,
        };
    }
}
