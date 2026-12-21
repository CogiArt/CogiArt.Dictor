// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Makes the plan of a draft with the owner's values in place of its placeholders, without any model: every given placeholder must
/// still be open in the draft and every value acceptable (<see cref="PlaceholderValues"/>); the values go into the fields as they
/// are and into the body of a Word draft escaped for the Markdown dialect. The new fields must pass the same limits as a plan of the
/// model (text fields, body, and sheets and slides read again by <see cref="SheetAnswerReader"/> and <see cref="SlidesAnswerReader"/>).
/// Nothing here keeps, prints or logs a value; a refusal names no value.
/// </summary>
public static class PlaceholderFill
{
    /// <param name="draft">The stored draft</param>
    /// <param name="typed">The typed value per placeholder</param>
    /// <param name="defaultLanguage">The owner's language, for a draft whose fields name none</param>
    /// <returns>The new plan; null when a placeholder is not open, a value is not acceptable or a limit is exceeded</returns>
    public static DraftPlan? Plan(Draft draft, IReadOnlyDictionary<string, string> typed, string defaultLanguage)
    {
        if (typed.Count is 0 or > PlaceholderFormat.MaxValuesPerRequest)
        {
            return null;
        }

        var fields = DraftFieldsJson.Read(draft.FieldsJson);
        var open = DraftPlaceholders.Find(draft.Subject, fields, draft.Body).ToHashSet(StringComparer.Ordinal);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (token, raw) in typed)
        {
            var value = raw?.Trim();
            if (!open.Contains(token) || !PlaceholderValues.IsAcceptable(value))
            {
                return null;
            }

            values[token] = value!;
        }

        var bodyValues = draft.Format == DraftFormat.Docx
            ? values.ToDictionary(pair => pair.Key, pair => PlaceholderValues.ForWordBody(pair.Value), StringComparer.Ordinal)
            : values;
        var body = DraftPlaceholders.Replace(draft.Body, bodyValues);
        var replaced = Checked(DraftFieldTexts.Map(fields, text => DraftPlaceholders.Replace(text, values)));
        if (replaced is null || body.Length > PlanLimits.BodyMaxLength)
        {
            return null;
        }

        return new DraftPlan(draft.TemplateKey, replaced.Language ?? defaultLanguage, replaced, body, draft.ComposedBy);
    }

    private static DraftFields? Checked(DraftFields fields)
    {
        var isDeck = fields.Slides is not null;
        var titleLimit = isDeck ? SlideLimits.TitleMaxLength : OrderLimits.FieldMaxLength;
        var subtitleLimit = isDeck ? SlideLimits.SubtitleMaxLength : OrderLimits.FieldMaxLength;
        var texts = new[] { fields.Subject, fields.Recipient, fields.Salutation, fields.Closing, fields.ValidUntil, fields.PaymentTerms }
            .Concat((fields.Positions ?? []).SelectMany(position => new[] { position.Description, position.Unit }));
        if (texts.Any(text => text is not null && text.Length > OrderLimits.FieldMaxLength)
            || fields.Title?.Length > titleLimit
            || fields.Subtitle?.Length > subtitleLimit)
        {
            return null;
        }

        if (fields.Sheets is null && fields.Slides is null)
        {
            return fields;
        }

        using var document = JsonDocument.Parse(DraftFieldsJson.Write(fields));
        try
        {
            return fields with
            {
                Sheets = fields.Sheets is null ? null : SheetAnswerReader.Read(document.RootElement, out _),
                Slides = isDeck ? SlidesAnswerReader.Read(document.RootElement) : null,
            };
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
