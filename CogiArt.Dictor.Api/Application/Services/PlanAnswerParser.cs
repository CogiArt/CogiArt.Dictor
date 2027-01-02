// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Checks the model's planning answer strictly against the template catalogue. The answer must be one JSON object (one code fence
/// around it is removed): <c>{"action":"question","question":"..."}</c> or <c>{"action":"draft","templateKey":"...","language":
/// "...","requestedLanguage":"...","recipientCountry":"..","fields":{...},"body":"..."}</c>. The document language is checked
/// against <see cref="DocumentLanguageRule"/> (the recipient decides, never the language of the person's text): a contradicting
/// language is refused for the retry; on the last attempt (<c>strictLanguage</c> false) the model's language is kept when Dictor
/// offers it, so its text and the printed labels stay in one language, and <see cref="DraftFields.LanguageExpected"/> names the language
/// the rule expected (a note on the draft card). An unknown template, a missing or empty required field, a field of the wrong type, a
/// quantity or price that is not a JSON number or out of range, or malformed JSON is refused with an English error that is sent
/// back to the model on the retry. Fields the template does not use are dropped; offer line totals and the grand total are always
/// computed here, never taken from the answer. The sheets of an Excel answer are checked by <see cref="SheetAnswerReader"/> (product
/// cells computed there, values the model sent into them only counted in <see cref="PlanParseResult.IgnoredComputedValues"/>); an
/// Excel draft has no body (a body in the answer is ignored). The slides of a PowerPoint answer are checked by
/// <see cref="SlidesAnswerReader"/> (a title slide put in front when missing); a deck has no body either.
/// </summary>
public static class PlanAnswerParser
{
    private const string Fence = "```";
    private const char LineFeed = '\n';

    /// <param name="answer">The model's answer</param>
    /// <param name="defaultLanguage">The default language of the person's details</param>
    /// <param name="strictLanguage">True refuses a language that contradicts the language rule; false keeps an offered one</param>
    public static PlanParseResult Parse(string? answer, string defaultLanguage, bool strictLanguage = true)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(Unfence(answer ?? string.Empty));
        }
        catch (JsonException)
        {
            return PlanParseResult.Invalid("The answer is not valid JSON. Answer with one JSON object and nothing else.");
        }

        using (document)
        {
            try
            {
                var plan = Read(document.RootElement, defaultLanguage, strictLanguage, out var ignoredComputedValues);
                return PlanParseResult.Valid(plan, ignoredComputedValues);
            }
            catch (FormatException exception)
            {
                return PlanParseResult.Invalid(exception.Message);
            }
        }
    }

    private static OrderPlan Read(JsonElement root, string defaultLanguage, bool strictLanguage, out int ignoredComputedValues)
    {
        ignoredComputedValues = 0;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("The answer must be one JSON object.");
        }

        var action = OptionalString(root, PlanAnswerKeys.Action, OrderLimits.TemplateKeyMaxLength);
        return action switch
        {
            PlanAnswerKeys.QuestionAction => OrderPlan.Ask(RequiredString(root, PlanAnswerKeys.Question, PlanLimits.QuestionMaxLength)),
            PlanAnswerKeys.DraftAction => OrderPlan.Make(ReadDraft(root, defaultLanguage, strictLanguage, out ignoredComputedValues)),
            _ => throw new FormatException("\"action\" must be \"draft\" or \"question\"."),
        };
    }

    private static DraftPlan ReadDraft(JsonElement root, string defaultLanguage, bool strictLanguage, out int ignoredComputedValues)
    {
        ignoredComputedValues = 0;
        var key = OptionalString(root, PlanAnswerKeys.TemplateKey, OrderLimits.TemplateKeyMaxLength);
        var template = TemplateCatalog.Find(key)
            ?? throw new FormatException(
                $"Unknown templateKey \"{key}\". Use one of: {string.Join(", ", TemplateCatalog.All.Select(candidate => candidate.Key))}.");

        var planLanguage = PlanLanguageReader.Read(root, defaultLanguage, strictLanguage);
        var language = planLanguage.Language;

        var fieldsElement = root.TryGetProperty(PlanAnswerKeys.Fields, out var found) ? found : default;
        if (fieldsElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Undefined or JsonValueKind.Null))
        {
            throw new FormatException("\"fields\" must be a JSON object.");
        }

        var used = template.RequiredFields.Concat(template.OptionalFields).ToHashSet(StringComparer.Ordinal);
        string? Text(string name) =>
            used.Contains(name) && fieldsElement.ValueKind == JsonValueKind.Object
                ? OptionalString(fieldsElement, name, OrderLimits.FieldMaxLength)
                : null;

        var positions = used.Contains(TemplateFieldNames.Positions) ? ReadPositions(fieldsElement) : null;
        var currency = used.Contains(TemplateFieldNames.Currency) ? ReadCurrency(Text(TemplateFieldNames.Currency)) : null;
        var sheets = used.Contains(TemplateFieldNames.Sheets) ? SheetAnswerReader.Read(fieldsElement, out ignoredComputedValues) : null;
        var isDeck = used.Contains(TemplateFieldNames.Slides);
        var slides = isDeck ? SlidesAnswerReader.Read(fieldsElement) : null;
        var fields = new DraftFields
        {
            Subject = Text(TemplateFieldNames.Subject),
            Title = isDeck
                ? SlidesAnswerReader.DeckText(fieldsElement, TemplateFieldNames.Title, SlideLimits.TitleMaxLength)
                : Text(TemplateFieldNames.Title),
            Subtitle = isDeck ? SlidesAnswerReader.DeckText(fieldsElement, TemplateFieldNames.Subtitle, SlideLimits.SubtitleMaxLength) : null,
            Recipient = Text(TemplateFieldNames.Recipient),
            Salutation = SalutationName.Shorten(Text(TemplateFieldNames.Salutation), Text(TemplateFieldNames.Recipient)),
            Closing = Text(TemplateFieldNames.Closing),
            ValidUntil = Text(TemplateFieldNames.ValidUntil),
            PaymentTerms = Text(TemplateFieldNames.PaymentTerms),
            Currency = currency,
            Positions = positions,
            Total = positions is null ? null : OfferCalculator.Total(positions),
            Sheets = sheets,
            Slides = slides,
            Language = language,
            LanguageFallback = planLanguage.Fallback,
            LanguageExpected = planLanguage.Expected,
        };

        foreach (var required in template.RequiredFields)
        {
            if (IsMissing(fields, required))
            {
                throw new FormatException($"The template \"{template.Key}\" needs the field \"{required}\" in \"fields\", not empty.");
            }
        }

        if (template.Format is DraftFormat.Xlsx or DraftFormat.Pptx)
        {
            return new DraftPlan(template.Key, language, fields, string.Empty, ComposerKind.Model);
        }

        var body = OptionalString(root, PlanAnswerKeys.Body, PlanLimits.BodyMaxLength) ?? string.Empty;
        if (template.Key != TemplateKeys.Offer && body.Length == 0)
        {
            throw new FormatException("\"body\" must be a non-empty string.");
        }

        return new DraftPlan(template.Key, language, fields, body, ComposerKind.Model);
    }

    private static bool IsMissing(DraftFields fields, string name) => name switch
    {
        TemplateFieldNames.Subject => string.IsNullOrEmpty(fields.Subject),
        TemplateFieldNames.Title => string.IsNullOrEmpty(fields.Title),
        TemplateFieldNames.Recipient => string.IsNullOrEmpty(fields.Recipient),
        TemplateFieldNames.Salutation => string.IsNullOrEmpty(fields.Salutation),
        TemplateFieldNames.Closing => string.IsNullOrEmpty(fields.Closing),
        TemplateFieldNames.Positions => fields.Positions is not { Count: > 0 },
        TemplateFieldNames.Sheets => fields.Sheets is not { Count: > 0 },
        TemplateFieldNames.Slides => fields.Slides is not { Count: > 0 },
        _ => throw new InvalidOperationException($"The catalogue names the unknown required field '{name}'."),
    };

    /// <param name="currency">A currency from the answer; empty gives the default</param>
    internal static string ReadCurrency(string? currency)
    {
        if (string.IsNullOrEmpty(currency))
        {
            return OfferLimits.DefaultCurrency;
        }

        var code = currency.ToUpperInvariant();
        if (code.Length != OfferLimits.CurrencyCodeLength || !code.All(char.IsAsciiLetterUpper))
        {
            throw new FormatException("\"currency\" must be an ISO code of three letters, for example \"CHF\" or \"EUR\".");
        }

        return code;
    }

    private static List<OfferPosition>? ReadPositions(JsonElement fields)
    {
        if (fields.ValueKind != JsonValueKind.Object
            || !fields.TryGetProperty(TemplateFieldNames.Positions, out var array)
            || array.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > OfferLimits.MaxPositions)
        {
            throw new FormatException($"\"positions\" must be an array of at most {OfferLimits.MaxPositions} objects.");
        }

        var positions = new List<OfferPosition>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("Every entry of \"positions\" must be a JSON object.");
            }

            var description = RequiredString(item, TemplateFieldNames.PositionDescription, OrderLimits.FieldMaxLength);
            var unit = OptionalString(item, TemplateFieldNames.PositionUnit, OrderLimits.FieldMaxLength) ?? string.Empty;
            var quantity = Number(item, TemplateFieldNames.PositionQuantity);
            var unitPrice = Number(item, TemplateFieldNames.PositionUnitPrice);
            if (quantity <= 0 || quantity > OfferLimits.MaxQuantity)
            {
                throw new FormatException($"\"quantity\" must be a number greater than 0 and at most {OfferLimits.MaxQuantity}.");
            }

            if (unitPrice < 0 || unitPrice > OfferLimits.MaxUnitPrice)
            {
                throw new FormatException($"\"unitPrice\" must be a number from 0 to {OfferLimits.MaxUnitPrice}.");
            }

            positions.Add(new OfferPosition(description, quantity, unit, unitPrice, OfferCalculator.LineTotal(quantity, unitPrice)));
        }

        return positions;
    }

    private static decimal Number(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var number))
        {
            throw new FormatException($"Every position needs \"{name}\" as a JSON number (no text, no currency).");
        }

        return number;
    }

    internal static string RequiredString(JsonElement element, string name, int maxLength) =>
        OptionalString(element, name, maxLength) is { Length: > 0 } value
            ? value
            : throw new FormatException($"\"{name}\" must be a non-empty string.");

    internal static string? OptionalString(JsonElement element, string name, int maxLength)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"\"{name}\" must be a string.");
        }

        var text = value.GetString()!.Trim();
        if (text.Length > maxLength)
        {
            throw new FormatException($"\"{name}\" is longer than {maxLength} characters.");
        }

        return text;
    }

    private static string Unfence(string answer)
    {
        var text = answer.ReplaceLineEndings(LineFeed.ToString()).Trim();
        if (text.StartsWith(Fence, StringComparison.Ordinal))
        {
            var firstBreak = text.IndexOf(LineFeed);
            text = firstBreak < 0 ? string.Empty : text[(firstBreak + 1)..];
            if (text.TrimEnd().EndsWith(Fence, StringComparison.Ordinal))
            {
                text = text.TrimEnd()[..^Fence.Length];
            }
        }

        return text.Trim();
    }
}
