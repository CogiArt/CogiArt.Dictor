// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using Shouldly;

namespace CogiArt.Dictor.Tests.Documents;

[TestFixture]
public class OpenXmlValidationGateTests
{
    [Test]
    public void A_document_with_schema_errors_is_rejected_with_the_first_errors()
    {
        var exception = Should.Throw<DocumentValidationException>(() => new OpenXmlValidationGate().EnsureValid(InvalidDocument()));

        exception.TotalErrorCount.ShouldBeGreaterThan(0);
        exception.Errors.Count.ShouldBeInRange(1, OpenXmlValidationGate.ReportedErrorLimit);
        exception.Message.ShouldContain("validation error");
    }

    private static byte[] InvalidDocument()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(new Paragraph(new Run(new Paragraph(new Run(new Text("nested")))))));
        }

        return stream.ToArray();
    }
}
