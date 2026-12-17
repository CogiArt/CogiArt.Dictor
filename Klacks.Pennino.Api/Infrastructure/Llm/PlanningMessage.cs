// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Builds the user message of the planning call: the context (date, default language, preferred template), the previous draft and
/// the whole conversation, each in its own delimited block. Any block tag inside a value is removed first, so the owner's text cannot
/// close a block and pose as an instruction. A retry adds the refused answer and the validation error.
/// </summary>
public static partial class PlanningMessage
{
    private const string NewLine = "\n";
    private const string ContextOpen = "<context>";
    private const string ContextClose = "</context>";
    private const string PreviousDraftOpen = "<previous_draft>";
    private const string PreviousDraftClose = "</previous_draft>";
    private const string ConversationOpen = "<conversation>";
    private const string ConversationClose = "</conversation>";
    private const string OwnerTextOpen = "<owner_text>";
    private const string OwnerTextClose = "</owner_text>";
    private const string QuestionOpen = "<pennino_question>";
    private const string QuestionClose = "</pennino_question>";
    private const string RefusedOpen = "<refused_answer>";
    private const string RefusedClose = "</refused_answer>";
    private const string TodayLabel = "Today: ";
    private const string LanguageLabel = "Default language: ";
    private const string PreferredLabel = "Template chosen by the owner: ";
    private const string NoPreference = "none (you choose)";
    private const string TemplateLabel = "Template: ";
    private const string FieldsLabel = "Fields (JSON): ";
    private const string BodyLabel = "Body:";
    private const string IsoDate = "yyyy-MM-dd";
    private const string RetryInstruction =
        "Your previous answer (in refused_answer) was refused: {0}\nAnswer again with one valid JSON object only, following every rule.";
    private const int RefusedAnswerMaxLength = 8000;

    /// <param name="request">The conversation, the previous draft and the context of the round</param>
    public static string Build(PlanningRequest request)
    {
        var message = new StringBuilder();
        message.Append(ContextOpen).Append(NewLine)
            .Append(TodayLabel).Append(request.Today.ToString(IsoDate, CultureInfo.InvariantCulture)).Append(NewLine)
            .Append(LanguageLabel).Append(request.DefaultLanguage).Append(NewLine)
            .Append(PreferredLabel).Append(string.IsNullOrEmpty(request.PreferredTemplateKey) ? NoPreference : Clean(request.PreferredTemplateKey))
            .Append(NewLine)
            .Append(ContextClose).Append(NewLine).Append(NewLine);

        if (request.PreviousDraft is { } previous)
        {
            message.Append(PreviousDraftOpen).Append(NewLine)
                .Append(TemplateLabel).Append(previous.TemplateKey).Append(NewLine)
                .Append(FieldsLabel).Append(Clean(previous.FieldsJson)).Append(NewLine)
                .Append(BodyLabel).Append(NewLine).Append(Clean(previous.Body)).Append(NewLine)
                .Append(PreviousDraftClose).Append(NewLine).Append(NewLine);
        }

        message.Append(ConversationOpen).Append(NewLine);
        foreach (var entry in request.Conversation)
        {
            var (open, close) = entry.Author == MessageAuthor.Pennino ? (QuestionOpen, QuestionClose) : (OwnerTextOpen, OwnerTextClose);
            message.Append(open).Append(NewLine).Append(Clean(entry.Text)).Append(NewLine).Append(close).Append(NewLine);
        }

        return message.Append(ConversationClose).Append(NewLine).ToString();
    }

    /// <param name="firstMessage">The message of the first call</param>
    /// <param name="refusedAnswer">The answer that was refused</param>
    /// <param name="error">Why it was refused</param>
    public static string Retry(string firstMessage, string refusedAnswer, string error)
    {
        var refused = Clean(refusedAnswer);
        if (refused.Length > RefusedAnswerMaxLength)
        {
            refused = refused[..RefusedAnswerMaxLength];
        }

        return new StringBuilder(firstMessage).Append(NewLine)
            .Append(RefusedOpen).Append(NewLine).Append(refused).Append(NewLine).Append(RefusedClose).Append(NewLine).Append(NewLine)
            .Append(string.Format(CultureInfo.InvariantCulture, RetryInstruction, error))
            .ToString();
    }

    /// <param name="value">A value from the owner, from a stored draft or from an earlier answer</param>
    internal static string Clean(string value) => BlockTag().Replace(value.ReplaceLineEndings(NewLine), string.Empty).Trim();

    [GeneratedRegex(
        @"<\s*/?\s*(context|previous_draft|conversation|owner_text|pennino_question|refused_answer)\b[^>]*>?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BlockTag();
}
