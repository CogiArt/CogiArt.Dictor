// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Builds the user message of the planning call: the context (date, default language by code and name, the country of the person's
/// address, every document language with an example date and amount in the format of that country, preferred template), the previous draft, the
/// texts of the attached files and the whole conversation, each in its own delimited block. Any block tag inside a value (also inside
/// an attachment text or file name) is removed first, repeated until none is left (a nested tag such as
/// <c>&lt;attach&lt;attachment&gt;ment&gt;</c> cannot rebuild one); in attachment texts and file names every <c>&lt;</c> left after that is replaced
/// by <c>‹</c>, so a document cannot form any tag at all. So neither the owner's text nor a document can close a block and pose as an
/// instruction. The attachment texts share <see cref="AttachmentLimits.MaxTextCharsPerPlanningCall"/> characters, newest round first;
/// what does not fit is cut or left out with a note. A retry adds the refused answer and the validation error.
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
    private const string RequestTextOpen = "<request_text>";
    private const string RequestTextClose = "</request_text>";
    private const string QuestionOpen = "<assistant_question>";
    private const string QuestionClose = "</assistant_question>";
    private const string AttachmentsOpen = "<attachments>";
    private const string AttachmentsClose = "</attachments>";
    private const string AttachmentOpen = "<attachment>";
    private const string AttachmentClose = "</attachment>";
    private const string FileLabel = "File: ";
    private const string RoundLabel = "Attached in round: ";
    private const string ContentLabel = "Content:";
    private const string CutNote = "[The text of this file was cut at the length limit.]";
    private const string LeftOutNote = "[Left out: the text limit was reached.]";
    private const string RefusedOpen = "<refused_answer>";
    private const string RefusedClose = "</refused_answer>";
    private const string TodayLabel = "Today: ";
    private const string LanguageLabel = "Default language: ";
    private const string CountryLabel = "Country of the person's address: ";
    private const string LanguagesLabel = "Document languages (code, name, how a date and an amount are written in the document):";
    private const string LanguageEntryFormat = "- {0} ({1}): {2}, {3}";
    private const string NameFormat = "{0} ({1})";
    private const decimal ExampleAmount = 1200m;
    private const string PreferredLabel = "Template chosen by the person: ";
    private const string NoPreference = "none (you choose)";
    private const string TemplateLabel = "Template: ";
    private const string FieldsLabel = "Fields (JSON): ";
    private const string BodyLabel = "Body:";
    private const string IsoDate = "yyyy-MM-dd";
    private const string RetryInstruction =
        "Your previous answer (in refused_answer) was refused: {0}\nAnswer again with one valid JSON object only, following every rule.";
    private const int RefusedAnswerMaxLength = 8000;
    private const char AngleBracket = '<';
    private const char NeutralAngle = '\u2039';

    /// <param name="request">The conversation, the previous draft and the context of the round</param>
    public static string Build(PlanningRequest request)
    {
        var defaultLanguage = DocumentLanguageCatalog.For(request.DefaultLanguage).Code;
        var message = new StringBuilder();
        message.Append(ContextOpen).Append(NewLine)
            .Append(TodayLabel).Append(request.Today.ToString(IsoDate, CultureInfo.InvariantCulture)).Append(NewLine)
            .Append(LanguageLabel)
            .Append(string.Format(CultureInfo.InvariantCulture, NameFormat, defaultLanguage, DocumentLanguageCatalog.EnglishName(defaultLanguage)))
            .Append(NewLine)
            .Append(CountryLabel).Append(request.Country).Append(NewLine)
            .Append(LanguagesLabel).Append(NewLine);
        AppendLanguages(message, request);
        message
            .Append(PreferredLabel).Append(string.IsNullOrEmpty(request.PreferredTemplateKey) ? NoPreference : Clean(request.PreferredTemplateKey))
            .Append(NewLine)
            .Append(ContextClose).Append(NewLine).Append(NewLine);

        if (request.PreviousDraft is { } previous)
        {
            message.Append(PreviousDraftOpen).Append(NewLine)
                .Append(TemplateLabel).Append(previous.TemplateKey).Append(NewLine)
                .Append(FieldsLabel).Append(Clean(DraftFieldsJson.Write(DraftFieldsJson.Read(previous.FieldsJson) with { SenderFromHouse = null, PlaceFromHouse = null, SignatureFromHouse = null }))).Append(NewLine)
                .Append(BodyLabel).Append(NewLine).Append(Clean(previous.Body)).Append(NewLine)
                .Append(PreviousDraftClose).Append(NewLine).Append(NewLine);
        }

        AppendAttachments(message, request.Attachments);

        message.Append(ConversationOpen).Append(NewLine);
        foreach (var entry in request.Conversation)
        {
            var (open, close) = entry.Author == MessageAuthor.Dictor ? (QuestionOpen, QuestionClose) : (RequestTextOpen, RequestTextClose);
            message.Append(open).Append(NewLine).Append(Clean(entry.Text)).Append(NewLine).Append(close).Append(NewLine);
        }

        return message.Append(ConversationClose).Append(NewLine).ToString();
    }

    private static void AppendLanguages(StringBuilder message, PlanningRequest request)
    {
        foreach (var language in DocumentLanguageCatalog.All)
        {
            var culture = DocumentCultures.For(language.Code, request.Country);
            message.AppendFormat(
                CultureInfo.InvariantCulture,
                LanguageEntryFormat,
                language.Code,
                DocumentLanguageCatalog.EnglishName(language.Code),
                DocumentCultures.Date(request.Today, culture),
                DocumentCultures.Money(ExampleAmount, culture))
                .Append(NewLine);
        }
    }

    private static void AppendAttachments(StringBuilder message, IReadOnlyList<AttachmentText> attachments)
    {
        if (attachments.Count == 0)
        {
            return;
        }

        var budget = AttachmentLimits.MaxTextCharsPerPlanningCall;
        var texts = new (string Text, bool Cut)[attachments.Count];
        for (var index = attachments.Count - 1; index >= 0; index--)
        {
            var text = CleanDocument(attachments[index].Text);
            var cut = attachments[index].Truncated || text.Length > budget;
            texts[index] = (SafeText.Cut(text, budget), cut);
            budget -= texts[index].Text.Length;
        }

        message.Append(AttachmentsOpen).Append(NewLine);
        for (var index = 0; index < attachments.Count; index++)
        {
            var attachment = attachments[index];
            message.Append(AttachmentOpen).Append(NewLine)
                .Append(FileLabel).Append(CleanDocument(attachment.FileName).ReplaceLineEndings(" ")).Append(NewLine)
                .Append(RoundLabel).Append(attachment.Round.ToString(CultureInfo.InvariantCulture)).Append(NewLine)
                .Append(ContentLabel).Append(NewLine);
            var (text, cut) = texts[index];
            if (text.Length == 0 && cut)
            {
                message.Append(LeftOutNote).Append(NewLine);
            }
            else
            {
                message.Append(text).Append(NewLine);
                if (cut)
                {
                    message.Append(CutNote).Append(NewLine);
                }
            }

            message.Append(AttachmentClose).Append(NewLine);
        }

        message.Append(AttachmentsClose).Append(NewLine).Append(NewLine);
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
    internal static string Clean(string value)
    {
        var text = value.ReplaceLineEndings(NewLine);
        while (true)
        {
            var cleaned = BlockTag().Replace(text, string.Empty);
            if (cleaned.Length == text.Length)
            {
                return cleaned.Trim();
            }

            text = cleaned;
        }
    }

    /// <param name="value">A text or file name that comes from an attached document</param>
    internal static string CleanDocument(string value) => Clean(value).Replace(AngleBracket, NeutralAngle);

    [GeneratedRegex(
        @"<\s*/?\s*(context|previous_draft|attachments|attachment|conversation|request_text|assistant_question|refused_answer)\b[^>]*>?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BlockTag();
}
