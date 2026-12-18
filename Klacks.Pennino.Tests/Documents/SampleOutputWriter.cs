// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Klacks.Pennino.Tests.Architecture;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// Writes the sample letter, the sample workbook, the sample decks (worst case and ordinary) and their PDF previews to <c>docs/samples</c>. Run by hand only (it changes checked-in files):
/// <c>dotnet test --filter FullyQualifiedName~SampleOutputWriter</c>.
/// </summary>
[TestFixture]
[Explicit("Writes docs/samples; run by hand.")]
public class SampleOutputWriter
{
    [Test]
    public async Task Write_the_sample_letter_and_its_preview()
    {
        var folder = Path.Combine(RepositoryPaths.RepositoryRoot(), "docs", "samples");
        Directory.CreateDirectory(folder);
        var letter = SampleLetters.Renderer().Render(SampleLetters.FullParsed());
        var converter = new LibreOfficePreviewConverter(Options.Create(new PreviewSettings()), NullLogger<LibreOfficePreviewConverter>.Instance);

        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-letter.docx"), letter);
        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-letter.pdf"), await converter.ConvertToPdfAsync(letter, FileExtensions.Docx, CancellationToken.None));
    }

    [Test]
    public async Task Write_the_sample_workbook_and_its_preview()
    {
        var folder = Path.Combine(RepositoryPaths.RepositoryRoot(), "docs", "samples");
        Directory.CreateDirectory(folder);
        var workbook = SampleSheets.Renderer().Render("Kostenaufstellung Sommerfest", SampleSheets.Sheets(), DocumentCultures.For("de", "CH"));
        var converter = new LibreOfficePreviewConverter(Options.Create(new PreviewSettings()), NullLogger<LibreOfficePreviewConverter>.Instance);

        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-sheet.xlsx"), workbook);
        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-sheet.pdf"), await converter.ConvertToPdfAsync(workbook, FileExtensions.Xlsx, CancellationToken.None));
    }

    [Test]
    public async Task Write_the_sample_decks_and_their_previews()
    {
        var folder = Path.Combine(RepositoryPaths.RepositoryRoot(), "docs", "samples");
        Directory.CreateDirectory(folder);
        var converter = new LibreOfficePreviewConverter(Options.Create(new PreviewSettings()), NullLogger<LibreOfficePreviewConverter>.Instance);
        var worstCase = SampleDecks.Renderer().Render("Grenzfall aller Folien", SampleDecks.WorstCase(), DocumentCultures.For("de", "CH"));
        var ordinary = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.Ordinary(), DocumentCultures.For("de", "CH"));

        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-slides.pptx"), worstCase);
        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-slides.pdf"), await converter.ConvertToPdfAsync(worstCase, FileExtensions.Pptx, CancellationToken.None));
        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-slides-ordinary.pptx"), ordinary);
        await File.WriteAllBytesAsync(Path.Combine(folder, "sample-slides-ordinary.pdf"), await converter.ConvertToPdfAsync(ordinary, FileExtensions.Pptx, CancellationToken.None));
    }
}
