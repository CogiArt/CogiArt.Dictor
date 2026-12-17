// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Documents;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The blocks an offer adds after its introduction: the positions table with the line totals and a bold total row, both computed
/// here from quantity and unit price, then the validity and the payment terms when given.
/// </summary>
public static class OfferBlocks
{
    private const string LabelSeparator = ": ";
    private const string CurrencySeparator = " ";
    private const int FirstPositionNumber = 1;

    /// <param name="fields">The offer fields with the positions</param>
    /// <param name="language">The document language</param>
    public static IReadOnlyList<DocumentBlock> Build(DraftFields fields, string language)
    {
        var labels = OfferLabelTexts.For(language);
        var currency = string.IsNullOrEmpty(fields.Currency) ? OfferLimits.DefaultCurrency : fields.Currency;
        var positions = (fields.Positions ?? [])
            .Select(position => position with { LineTotal = OfferCalculator.LineTotal(position.Quantity, position.UnitPrice) })
            .ToList();

        var header = Row(
            labels.Position,
            labels.Description,
            labels.Quantity,
            labels.Unit,
            labels.UnitPrice + CurrencySeparator + currency,
            labels.LineTotal + CurrencySeparator + currency);
        var rows = positions
            .Select((position, index) => Row(
                (index + FirstPositionNumber).ToString(CultureInfo.InvariantCulture),
                position.Description,
                DocumentLanguageFormats.Quantity(position.Quantity, language),
                position.Unit,
                DocumentLanguageFormats.Money(position.UnitPrice, language),
                DocumentLanguageFormats.Money(position.LineTotal, language)))
            .ToList();
        rows.Add(BoldRow(
            string.Empty,
            labels.Total + CurrencySeparator + currency,
            string.Empty,
            string.Empty,
            string.Empty,
            DocumentLanguageFormats.Money(OfferCalculator.Total(positions), language)));

        var blocks = new List<DocumentBlock> { new TableBlock(header, rows) };
        AddLabelled(blocks, labels.ValidUntil, fields.ValidUntil);
        AddLabelled(blocks, labels.PaymentTerms, fields.PaymentTerms);
        return blocks;
    }

    private static void AddLabelled(List<DocumentBlock> blocks, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            blocks.Add(new ParagraphBlock([new InlineRun(label + LabelSeparator, InlineStyle.Bold), new InlineRun(value)]));
        }
    }

    private static TableRow Row(params string[] cells) =>
        new(cells.Select(cell => (IReadOnlyList<InlineRun>)[new InlineRun(cell)]).ToList());

    private static TableRow BoldRow(params string[] cells) =>
        new(cells.Select(cell => (IReadOnlyList<InlineRun>)[new InlineRun(cell, InlineStyle.Bold)]).ToList());
}
