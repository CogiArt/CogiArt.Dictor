// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Tests.Llm;

namespace Klacks.Pennino.Tests.Documents;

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
            [new SheetColumn("Name", Klacks.Pennino.Api.Domain.Enums.SheetColumnType.Text, null, false), new SheetColumn("Tage", Klacks.Pennino.Api.Domain.Enums.SheetColumnType.Number, null, true)],
            [[SheetCell.OfText("Anna"), SheetCell.OfNumber(2.5m)], [SheetCell.OfText("Ben"), null]]);
        var third = PlanAnswerParser.Parse(PlanAnswers.ProductSheet, "de").Plan!.Draft!.Fields.Sheets!.Single();
        return [first, second, third];
    }

    internal static ExcelWorkbookRenderer Renderer() =>
        new(new FixedTimeProvider(new DateTimeOffset(2026, 12, 17, 9, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(1)), new OpenXmlValidationGate());
}
