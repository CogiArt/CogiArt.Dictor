// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Makes the draft of one round from a validated plan and stores its files with their SHA-256. A Word template is built, rendered,
/// validated and converted into a PDF preview (a failed preview leaves a draft without preview; the Word file is still made). An
/// Excel template is rendered from its checked sheets (the server computes the totals) and previewed the same way; it has no body. A PowerPoint template is rendered from its checked slides and previewed the same way (one PDF
/// page per slide, speaker notes are not in the preview); it has no body either. A
/// Markdown template stores the normalised UTF-8 text itself (<see cref="MarkdownFile"/>), without LibreOffice and without preview.
/// When the preview step ends in a cancellation or any failure other than a refused conversion, the files stored so far are deleted.
/// Nothing is written to the database here. A letter or offer whose sender or place came from the house is not made again without
/// it, neither in a new round nor when placeholders are filled in (<see cref="SenderUnavailableException"/>, before any file is
/// stored).
/// </summary>
/// <param name="contentBuilder">Turns a Word plan into letter content</param>
/// <param name="house">Gives the address of the house for a letter whose own sender or place is empty</param>
/// <param name="renderer">Renders and validates the Word document</param>
/// <param name="workbookRenderer">Renders and validates the Excel workbook</param>
/// <param name="deckRenderer">Renders and validates the PowerPoint deck</param>
/// <param name="previewConverter">Makes the PDF preview</param>
/// <param name="files">Keeps the bytes on disk</param>
/// <param name="time">The creation time of the draft</param>
/// <param name="logger">Records a failed preview</param>
public sealed class DraftPipeline(
    WordContentBuilder contentBuilder,
    OwnerHouseDetails house,
    IDocumentRenderer renderer,
    IWorkbookRenderer workbookRenderer,
    IDeckRenderer deckRenderer,
    IPreviewConverter previewConverter,
    IFileStore files,
    TimeProvider time,
    ILogger<DraftPipeline> logger)
{
    /// <param name="plan">The validated plan</param>
    /// <param name="profile">The owner's details (sender, place, signature, country of the date and number format)</param>
    /// <param name="previous">The latest draft of the order, null in its first round</param>
    public async Task<BuiltDraft> BuildAsync(DraftPlan plan, OwnerProfile profile, Draft? previous, CancellationToken cancellationToken)
    {
        var before = previous is null ? null : DraftFieldsJson.Read(previous.FieldsJson);
        if (plan.TemplateKey == TemplateKeys.Offer)
        {
            var hadOffer = previous?.TemplateKey == TemplateKeys.Offer;
            var ofCountry = plan.Fields.Currency is null && !hadOffer ? await house.CurrencyAsync(cancellationToken) : null;
            plan = plan with
            {
                Fields = plan.Fields with { Currency = OfferCurrency.Choose(plan.Fields.Currency, hadOffer, before?.Currency, ofCountry) },
            };
        }

        return await BuildAsync(Guid.NewGuid(), plan, profile, before, cancellationToken);
    }

    /// <summary>Makes the files of a stored draft again from its changed plan; the draft keeps its id.</summary>
    /// <param name="draftId">The id of the stored draft</param>
    /// <param name="plan">The changed plan</param>
    /// <param name="profile">The owner's details</param>
    public Task<BuiltDraft> RebuildAsync(Guid draftId, DraftPlan plan, OwnerProfile profile, CancellationToken cancellationToken) =>
        BuildAsync(draftId, plan, profile, plan.Fields, cancellationToken);

    private async Task<BuiltDraft> BuildAsync(
        Guid draftId, DraftPlan plan, OwnerProfile profile, DraftFields? before, CancellationToken cancellationToken)
    {
        var template = TemplateCatalog.Find(plan.TemplateKey)
            ?? throw new InvalidOperationException($"The plan names the unknown template '{plan.TemplateKey}'.");
        var culture = DocumentCultures.For(plan.Language, profile.Country);
        var draft = new Draft
        {
            Id = draftId,
            State = DraftState.AwaitingRelease,
            CreatedUtc = time.GetUtcNow().UtcDateTime,
            ComposedBy = plan.ComposedBy,
            TemplateKey = template.Key,
            Format = template.Format,
            Subject = plan.Fields.Subject ?? plan.Fields.Title ?? string.Empty,
            FieldsJson = DraftFieldsJson.Write(WithTotalText(plan.Fields, culture)),
        };

        if (template.Format == DraftFormat.Markdown)
        {
            draft.Body = MarkdownFile.Normalize(plan.Body);
            var markdown = await StoreAsync(draft.Id, DraftFileKind.Markdown, MarkdownFile.Bytes(draft.Body), FileExtensions.Markdown, cancellationToken);
            return new BuiltDraft(draft, [markdown]);
        }

        if (template.Format == DraftFormat.Xlsx)
        {
            draft.Body = string.Empty;
            var sheets = plan.Fields.Sheets
                ?? throw new InvalidOperationException("An Excel plan has no sheets.");
            var workbook = workbookRenderer.Render(draft.Subject, sheets, culture);
            return await WithPreviewAsync(draft, DraftFileKind.Xlsx, workbook, FileExtensions.Xlsx, cancellationToken);
        }

        if (template.Format == DraftFormat.Pptx)
        {
            draft.Body = string.Empty;
            var slides = plan.Fields.Slides
                ?? throw new InvalidOperationException("A PowerPoint plan has no slides.");
            var deck = deckRenderer.Render(draft.Subject, slides, culture);
            return await WithPreviewAsync(draft, DraftFileKind.Pptx, deck, FileExtensions.Pptx, cancellationToken);
        }

        draft.Body = plan.Body;
        var needsHouse = template.Key != TemplateKeys.Note
            && (string.IsNullOrWhiteSpace(profile.Sender) || string.IsNullOrWhiteSpace(profile.Place) || string.IsNullOrWhiteSpace(profile.Signature));
        var letterhead = needsHouse ? await house.LetterheadAsync(cancellationToken) : null;
        var content = contentBuilder.Build(plan, profile, letterhead);
        var carried = template.Key == TemplateKeys.Note ? null : before;
        var senderFromHouse = FromHouse(profile.Sender, content.Sender, carried?.SenderFromHouse);
        var placeFromHouse = FromHouse(profile.Place, content.Place, carried?.PlaceFromHouse);
        var signatureFromHouse = FromHouse(profile.Signature, content.SignatureName, carried?.SignatureFromHouse);
        draft.FieldsJson = DraftFieldsJson.Write(
            WithTotalText(plan.Fields, culture) with
            {
                SenderFromHouse = senderFromHouse,
                PlaceFromHouse = placeFromHouse,
                SignatureFromHouse = signatureFromHouse,
            });
        var document = renderer.Render(content);
        return await WithPreviewAsync(draft, DraftFileKind.Docx, document, FileExtensions.Docx, cancellationToken);
    }

    /// <summary>Deletes the files of a draft whose rows were not stored.</summary>
    /// <param name="built">The draft that was not stored</param>
    public void DeleteFiles(BuiltDraft built)
    {
        foreach (var file in built.Files)
        {
            files.Delete(file.StorageKey);
        }
    }

    /// <returns>True when the printed value came from the house, null when not</returns>
    private static bool? FromHouse(string own, string printed, bool? before)
    {
        if (!string.IsNullOrWhiteSpace(own))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(printed))
        {
            return true;
        }

        return before == true ? throw new SenderUnavailableException() : null;
    }

    private static DraftFields WithTotalText(DraftFields fields, DocumentCulture culture) =>
        fields.Total is { } total ? fields with { TotalText = DocumentCultures.Money(total, culture) } : fields;

    private async Task<BuiltDraft> WithPreviewAsync(
        Draft draft, DraftFileKind kind, byte[] document, string extension, CancellationToken cancellationToken)
    {
        var stored = new List<DraftFile> { await StoreAsync(draft.Id, kind, document, extension, cancellationToken) };
        try
        {
            var pdf = await previewConverter.ConvertToPdfAsync(document, extension, cancellationToken);
            stored.Add(await StoreAsync(draft.Id, DraftFileKind.PdfPreview, pdf, FileExtensions.Pdf, cancellationToken));
            draft.PreviewAvailable = true;
        }
        catch (PreviewConversionException exception)
        {
            logger.LogWarning("The preview of a draft could not be made: {Reason}", exception.Message);
        }
        catch
        {
            DeleteFiles(new BuiltDraft(draft, stored));
            throw;
        }

        return new BuiltDraft(draft, stored);
    }

    private async Task<DraftFile> StoreAsync(
        Guid draftId, DraftFileKind kind, byte[] bytes, string extension, CancellationToken cancellationToken) =>
        new()
        {
            Id = Guid.NewGuid(),
            DraftId = draftId,
            Kind = kind,
            Sha256 = Sha256Hex.Of(bytes),
            SizeBytes = bytes.LongLength,
            StorageKey = await files.SaveAsync(bytes, extension, cancellationToken),
        };
}
