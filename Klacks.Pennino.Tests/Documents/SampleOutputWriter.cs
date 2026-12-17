// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Klacks.Pennino.Tests.Architecture;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// Writes the sample letter and its PDF preview to <c>docs/samples</c>. Run by hand only (it changes checked-in files):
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
}
