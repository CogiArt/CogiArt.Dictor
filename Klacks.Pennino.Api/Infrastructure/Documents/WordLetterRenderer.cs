// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Models.Documents;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Builds a Word letter in code: A4 with 2.5 cm margins, sender block top right, recipient block left (window envelope), place and
/// date line, subject, salutation, body blocks, closing and signature name, each field in a tagged content control. Part ids, zip
/// entries and core property timestamps are fixed, so the same letter at the same clock time gives the same bytes. Every result
/// passes <see cref="OpenXmlValidationGate"/>.
/// </summary>
/// <param name="time">Supplies the local date of the date line and the UTC time of the core properties</param>
/// <param name="settings">The default place and the culture of the date line</param>
/// <param name="validationGate">Rejects a document with Open XML validation errors</param>
public sealed class WordLetterRenderer(TimeProvider time, IOptions<LetterSettings> settings, OpenXmlValidationGate validationGate)
    : IDocumentRenderer
{
    private const string MainDocumentPartId = "rIdMain";
    private const string MainDocumentContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";
    private const string StylesPartId = "rIdStyles";
    private const string NumberingPartId = "rIdNumbering";
    private const string CorePropertiesPartId = "rIdCore";
    private const string CorePropertiesContentType = "application/vnd.openxmlformats-package.core-properties+xml";

    /// <param name="letter">The fields and body blocks of the letter</param>
    /// <returns>The bytes of a valid .docx file</returns>
    public byte[] Render(LetterContent letter)
    {
        var numbering = new WordNumbering();
        var body = BuildBody(letter, new WordBlockWriter(numbering));

        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = document.AddNewPart<MainDocumentPart>(MainDocumentContentType, MainDocumentPartId);
            main.Document = new Document(body);
            main.AddNewPart<StyleDefinitionsPart>(StylesPartId).Styles = WordStyleSheet.Build(CultureNameOf(letter));
            main.AddNewPart<NumberingDefinitionsPart>(NumberingPartId).Numbering = numbering.Build();

            var core = document.AddNewPart<CoreFilePropertiesPart>(CorePropertiesContentType, CorePropertiesPartId);
            using var coreStream = new MemoryStream(CorePropertiesXml.Write(letter.Subject, time.GetUtcNow()));
            core.FeedData(coreStream);
        }

        var bytes = DeterministicZip.Normalize(stream.ToArray());
        validationGate.EnsureValid(bytes);
        return bytes;
    }

    private Body BuildBody(LetterContent letter, WordBlockWriter writer)
    {
        var body = new Body();
        AppendField(body, LetterFieldTags.Sender, LetterFieldTags.SenderAlias, LetterFieldTags.SenderId,
            AddressLines(letter.Sender, JustificationValues.Right, null));
        AppendField(body, LetterFieldTags.Recipient, LetterFieldTags.RecipientAlias, LetterFieldTags.RecipientId,
            AddressLines(letter.Recipient, JustificationValues.Left, WordLayout.RecipientBeforeTwips));
        AppendField(body, LetterFieldTags.Date, LetterFieldTags.DateAlias, LetterFieldTags.DateId,
            [SingleLine(DateLine(letter), WordStyleIds.Normal, WordLayout.DateLineBeforeTwips)]);
        AppendField(body, LetterFieldTags.Subject, LetterFieldTags.SubjectAlias, LetterFieldTags.SubjectId,
            TextLine(letter.Subject, WordStyleIds.Title, WordLayout.SubjectBeforeTwips));
        AppendField(body, LetterFieldTags.Salutation, LetterFieldTags.SalutationAlias, LetterFieldTags.SalutationId,
            TextLine(letter.Salutation, WordStyleIds.Normal, WordLayout.SalutationBeforeTwips));
        AppendField(body, LetterFieldTags.Body, LetterFieldTags.BodyAlias, LetterFieldTags.BodyId, writer.Write(letter.Body).ToList());
        AppendField(body, LetterFieldTags.Closing, LetterFieldTags.ClosingAlias, LetterFieldTags.ClosingId,
            TextLine(letter.Closing, WordStyleIds.Normal, WordLayout.ClosingBeforeTwips));
        AppendField(body, LetterFieldTags.Signature, LetterFieldTags.SignatureAlias, LetterFieldTags.SignatureId,
            TextLine(letter.SignatureName, WordStyleIds.Normal, WordLayout.SignatureBeforeTwips));
        body.Append(PageSection());
        return body;
    }

    private string DateLine(LetterContent letter)
    {
        var culture = CultureInfo.GetCultureInfo(CultureNameOf(letter));
        var format = string.IsNullOrWhiteSpace(letter.DateFormat) ? LetterDateLine.DateFormat : letter.DateFormat;
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        return LetterDateLine.Format(string.IsNullOrWhiteSpace(letter.Place) ? settings.Value.Place : letter.Place, today, culture, format);
    }

    private string CultureNameOf(LetterContent letter) =>
        string.IsNullOrWhiteSpace(letter.CultureName) ? settings.Value.CultureName : letter.CultureName;

    private static void AppendField(Body body, string tag, string alias, int id, IReadOnlyList<OpenXmlElement> content)
    {
        if (content.Count == 0)
        {
            return;
        }

        body.Append(new SdtBlock(
            new SdtProperties(new SdtAlias { Val = alias }, new Tag { Val = tag }, new SdtId { Val = id }),
            new SdtContentBlock(content)));
    }

    private static IReadOnlyList<OpenXmlElement> AddressLines(string text, JustificationValues justification, int? firstLineBeforeTwips)
    {
        var lines = SplitLines(text);
        return lines
            .Select((line, index) => (OpenXmlElement)SingleLine(
                line,
                WordStyleIds.Address,
                index == 0 ? firstLineBeforeTwips : null,
                justification))
            .ToList();
    }

    private static IReadOnlyList<OpenXmlElement> TextLine(string text, string styleId, int beforeTwips) =>
        string.IsNullOrWhiteSpace(text) ? [] : [SingleLine(text.Trim(), styleId, beforeTwips)];

    private static Paragraph SingleLine(string text, string styleId, int? beforeTwips, JustificationValues? justification = null)
    {
        var properties = new ParagraphProperties(new ParagraphStyleId { Val = styleId });
        if (beforeTwips is { } before)
        {
            properties.Append(new SpacingBetweenLines { Before = before.ToString(CultureInfo.InvariantCulture) });
        }

        if (justification is { } value)
        {
            properties.Append(new Justification { Val = value });
        }

        return new Paragraph(properties, new Run(new Text(XmlTextSanitizer.Clean(text)) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static List<string> SplitLines(string text)
    {
        var lines = text.ReplaceLineEndings(MarkdownSyntax.LineBreak).Split(MarkdownSyntax.LineBreak).Select(line => line.Trim()).ToList();
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        while (lines.Count > 0 && lines[0].Length == 0)
        {
            lines.RemoveAt(0);
        }

        return lines;
    }

    private static SectionProperties PageSection() =>
        new(
            new PageSize { Width = (uint)WordLayout.PageWidthTwips, Height = (uint)WordLayout.PageHeightTwips },
            new PageMargin
            {
                Top = WordLayout.MarginTwips,
                Right = (uint)WordLayout.MarginTwips,
                Bottom = WordLayout.MarginTwips,
                Left = (uint)WordLayout.MarginTwips,
                Header = (uint)WordLayout.HeaderFooterDistanceTwips,
                Footer = (uint)WordLayout.HeaderFooterDistanceTwips,
                Gutter = 0U,
            });
}
