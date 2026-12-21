// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Presentation.Constants;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// The exhaustive format switches: every draft format has its primary file kind, extension and media type; a PowerPoint deck is a
/// primary file, a preview is not.
/// </summary>
[TestFixture]
public class DraftFormatSwitchTests
{
    [TestCase(DraftFormat.Docx, DraftFileKind.Docx, ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [TestCase(DraftFormat.Markdown, DraftFileKind.Markdown, ".md", "text/markdown; charset=utf-8")]
    [TestCase(DraftFormat.Xlsx, DraftFileKind.Xlsx, ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [TestCase(DraftFormat.Pptx, DraftFileKind.Pptx, ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation")]
    public void Every_format_has_its_file_kind_extension_and_media_type(DraftFormat format, DraftFileKind kind, string extension, string mediaType)
    {
        DraftFiles.PrimaryKind(format).ShouldBe(kind);
        DraftFiles.ExtensionOf(kind).ShouldBe(extension);
        DraftFiles.IsPrimary(kind).ShouldBeTrue();
        DocumentMediaTypes.Of(format).ShouldBe(mediaType);
    }

    [Test]
    public void Every_draft_format_is_covered()
    {
        foreach (var format in Enum.GetValues<DraftFormat>())
        {
            Should.NotThrow(() => DocumentMediaTypes.Of(format));
            Should.NotThrow(() => DraftFiles.ExtensionOf(DraftFiles.PrimaryKind(format)));
        }

        DraftFiles.IsPrimary(DraftFileKind.PdfPreview).ShouldBeFalse();
    }
}
