// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using CogiArt.Dictor.Api.Domain.Exceptions;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Lets a Word document, an Excel workbook or a PowerPoint deck pass only when the Open XML validator (Office 2019 rules) finds no error; otherwise it
/// throws <see cref="DocumentValidationException"/> with the first <see cref="ReportedErrorLimit"/> errors.
/// </summary>
public sealed class OpenXmlValidationGate
{
    public const int ReportedErrorLimit = 5;
    private const FileFormatVersions ValidationVersion = FileFormatVersions.Office2019;

    /// <param name="document">The bytes of a .docx file</param>
    public void EnsureValid(byte[] document)
    {
        using var stream = new MemoryStream(document, writable: false);
        using var wordDocument = WordprocessingDocument.Open(stream, isEditable: false);
        Check(wordDocument);
    }

    /// <param name="workbook">The bytes of a .xlsx file</param>
    public void EnsureValidWorkbook(byte[] workbook)
    {
        using var stream = new MemoryStream(workbook, writable: false);
        using var spreadsheet = SpreadsheetDocument.Open(stream, isEditable: false);
        Check(spreadsheet);
    }

    /// <param name="presentation">The bytes of a .pptx file</param>
    public void EnsureValidPresentation(byte[] presentation)
    {
        using var stream = new MemoryStream(presentation, writable: false);
        using var deck = PresentationDocument.Open(stream, isEditable: false);
        Check(deck);
    }

    private static void Check(OpenXmlPackage package)
    {
        var errors = new OpenXmlValidator(ValidationVersion).Validate(package).ToList();
        if (errors.Count == 0)
        {
            return;
        }

        var reported = errors
            .Take(ReportedErrorLimit)
            .Select(error => $"{error.Part?.Uri}{error.Path?.XPath}: {error.Description}")
            .ToList();
        throw new DocumentValidationException(reported, errors.Count);
    }
}
