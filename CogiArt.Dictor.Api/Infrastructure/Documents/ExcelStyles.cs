// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Spreadsheet;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// The cell styles of one workbook: a regular and a bold font, one number format per column type (currency with its ISO code, the
/// date in the short date order of the document culture) and a text style with Excel's quote prefix, so a text that starts like a formula
/// stays text even after the cell is edited. Styles are numbered in the order they are first asked for, so the same workbook gives
/// the same style sheet.
/// </summary>
/// <param name="culture">The culture of the document (date order)</param>
internal sealed class ExcelStyles(DocumentCulture culture)
{
    private const uint GeneralFormatId = 0;
    private const uint IntegerFormatId = 3;
    private const uint PercentFormatId = 10;
    private const uint FirstCustomFormatId = 164;
    private const uint RegularFontId = 0;
    private const uint BoldFontId = 1;
    private const double FontSizePoints = 11;
    private const string FontFamilyName = "Calibri";
    private const string NormalStyleName = "Normal";
    private const string CurrencyFormat = "\"{0} \"#,##0.00";

    private readonly Dictionary<string, uint> _customFormats = new(StringComparer.Ordinal);
    private readonly List<(uint FormatId, bool Bold, bool QuotePrefix)> _styles = [(GeneralFormatId, false, false)];

    /// <summary>The bold text style of the header row and the total label.</summary>
    internal uint BoldText => Style(GeneralFormatId, bold: true, quotePrefix: false);

    /// <summary>The text style of a cell whose text starts like a formula.</summary>
    internal uint QuotedText => Style(GeneralFormatId, bold: false, quotePrefix: true);

    /// <summary>The bold text style of a header cell whose text starts like a formula.</summary>
    internal uint QuotedBoldText => Style(GeneralFormatId, bold: true, quotePrefix: true);

    /// <param name="column">The column of the cell</param>
    /// <param name="bold">True in the total row</param>
    internal uint ForColumn(SheetColumn column, bool bold) => Style(FormatOf(column), bold, quotePrefix: false);

    internal Stylesheet Build()
    {
        var stylesheet = new Stylesheet();
        if (_customFormats.Count > 0)
        {
            stylesheet.Append(new NumberingFormats(_customFormats
                    .OrderBy(format => format.Value)
                    .Select(format => new NumberingFormat { NumberFormatId = format.Value, FormatCode = format.Key }))
            { Count = (uint)_customFormats.Count });
        }

        stylesheet.Append(
            new Fonts(MakeFont(bold: false), MakeFont(bold: true)) { Count = 2U },
            new Fills(
                new Fill(new PatternFill { PatternType = PatternValues.None }),
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 })) { Count = 2U },
            new Borders(new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder())) { Count = 1U },
            new CellStyleFormats(new CellFormat { NumberFormatId = GeneralFormatId, FontId = RegularFontId, FillId = 0U, BorderId = 0U }) { Count = 1U },
            new CellFormats(_styles.Select(CellFormatOf)) { Count = (uint)_styles.Count },
            new CellStyles(new CellStyle { Name = NormalStyleName, FormatId = 0U, BuiltinId = 0U }) { Count = 1U });
        return stylesheet;
    }

    private uint FormatOf(SheetColumn column) => column.Type switch
    {
        SheetColumnType.Integer => IntegerFormatId,
        SheetColumnType.Percent => PercentFormatId,
        SheetColumnType.Currency => Custom(string.Format(
            System.Globalization.CultureInfo.InvariantCulture, CurrencyFormat, column.Currency ?? OfferLimits.DefaultCurrency)),
        SheetColumnType.Date => Custom(culture.ExcelDatePattern),
        _ => GeneralFormatId,
    };

    private uint Custom(string formatCode)
    {
        if (!_customFormats.TryGetValue(formatCode, out var id))
        {
            id = FirstCustomFormatId + (uint)_customFormats.Count;
            _customFormats.Add(formatCode, id);
        }

        return id;
    }

    private uint Style(uint formatId, bool bold, bool quotePrefix)
    {
        var index = _styles.IndexOf((formatId, bold, quotePrefix));
        if (index < 0)
        {
            _styles.Add((formatId, bold, quotePrefix));
            index = _styles.Count - 1;
        }

        return (uint)index;
    }

    private static CellFormat CellFormatOf((uint FormatId, bool Bold, bool QuotePrefix) style)
    {
        var format = new CellFormat
        {
            NumberFormatId = style.FormatId,
            FontId = style.Bold ? BoldFontId : RegularFontId,
            FillId = 0U,
            BorderId = 0U,
            FormatId = 0U,
        };
        if (style.FormatId != GeneralFormatId)
        {
            format.ApplyNumberFormat = true;
        }

        if (style.Bold)
        {
            format.ApplyFont = true;
        }

        if (style.QuotePrefix)
        {
            format.QuotePrefix = true;
        }

        return format;
    }

    private static Font MakeFont(bool bold)
    {
        var font = new Font();
        if (bold)
        {
            font.Append(new Bold());
        }

        font.Append(new FontSize { Val = FontSizePoints }, new FontName { Val = FontFamilyName });
        return font;
    }
}
