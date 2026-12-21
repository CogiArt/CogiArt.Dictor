// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Application.Services;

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
    /// <param name="culture">The culture of the document (labels, amounts)</param>
    public static IReadOnlyList<DocumentBlock> Build(DraftFields fields, DocumentCulture culture)
    {
        var labels = culture.Labels;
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
                DocumentCultures.Quantity(position.Quantity, culture),
                position.Unit,
                DocumentCultures.Money(position.UnitPrice, culture),
                DocumentCultures.Money(position.LineTotal, culture)))
            .ToList();
        rows.Add(BoldRow(
            string.Empty,
            labels.Total + CurrencySeparator + currency,
            string.Empty,
            string.Empty,
            string.Empty,
            DocumentCultures.Money(OfferCalculator.Total(positions), culture)));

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
