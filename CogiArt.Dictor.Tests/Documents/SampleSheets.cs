// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Tests.Llm;

namespace CogiArt.Dictor.Tests.Documents;

/// <summary>
/// A sample workbook for the renderer tests: the sheet of <see cref="PlanAnswers.Sheet"/> (every column type, a currency total, a
/// formula-looking text), a second sheet, the product sheet of <see cref="PlanAnswers.ProductSheet"/> (amounts computed by the server, a
/// credit line, an empty row) and a renderer with a fixed clock.
/// </summary>
internal static class SampleSheets
{
    internal static IReadOnlyList<SheetPlan> Sheets()
    {
        var first = PlanAnswerParser.Parse(PlanAnswers.Sheet, "de").Plan!.Draft!.Fields.Sheets!.Single();
        var second = new SheetPlan(
            "Ferien d'été",
            [new SheetColumn("Name", CogiArt.Dictor.Api.Domain.Enums.SheetColumnType.Text, null, false), new SheetColumn("Tage", CogiArt.Dictor.Api.Domain.Enums.SheetColumnType.Number, null, true)],
            [[SheetCell.OfText("Anna"), SheetCell.OfNumber(2.5m)], [SheetCell.OfText("Ben"), null]]);
        var third = PlanAnswerParser.Parse(PlanAnswers.ProductSheet, "de").Plan!.Draft!.Fields.Sheets!.Single();
        return [first, second, third];
    }

    internal static ExcelWorkbookRenderer Renderer() =>
        new(new FixedTimeProvider(new DateTimeOffset(2026, 12, 17, 9, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(1)), new OpenXmlValidationGate());
}
