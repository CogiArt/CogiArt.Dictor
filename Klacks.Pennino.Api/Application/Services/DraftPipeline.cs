// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Models.Documents;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Makes the draft of one round: compose (verbatim, or by the model when the order asks for it), parse the Markdown body, render
/// and validate the Word letter, store its bytes with their SHA-256, and convert a PDF preview. A failed preview leaves a draft
/// without preview (<see cref="Draft.PreviewAvailable"/> false); the Word file is still made. Nothing is written to the database here.
/// </summary>
/// <param name="composers">The registered composers; the model composer may be missing</param>
/// <param name="parser">Parses the Markdown dialect</param>
/// <param name="renderer">Renders and validates the Word letter</param>
/// <param name="previewConverter">Makes the PDF preview</param>
/// <param name="files">Keeps the bytes on disk</param>
/// <param name="time">The creation time of the draft</param>
/// <param name="logger">Records a failed preview or model call (kind only)</param>
public sealed class DraftPipeline(
    IEnumerable<IContentComposer> composers,
    IContentParser parser,
    IDocumentRenderer renderer,
    IPreviewConverter previewConverter,
    IFileStore files,
    TimeProvider time,
    ILogger<DraftPipeline> logger)
{
    /// <param name="request">The order (with the letter fields of this round) and the texts of all rounds</param>
    /// <returns>The draft with its stored files; noModel when the order wants the model and none is configured; modelFailed (with
    /// the failure kind as reason) when the model call failed</returns>
    public async Task<Outcome<BuiltDraft>> BuildAsync(CompositionRequest request, CancellationToken cancellationToken)
    {
        var kind = request.Order.UseModel ? ComposerKind.Model : ComposerKind.Verbatim;
        var composer = composers.FirstOrDefault(candidate => candidate.Kind == kind);
        if (composer is null)
        {
            return Outcome<BuiltDraft>.Fail(ErrorCodes.NoModel);
        }

        ComposedLetter composed;
        try
        {
            composed = await composer.ComposeAsync(request, cancellationToken);
        }
        catch (ModelNotConfiguredException)
        {
            return Outcome<BuiltDraft>.Fail(ErrorCodes.NoModel);
        }
        catch (ModelCallFailedException exception)
        {
            logger.LogWarning("The model call of a draft failed: {Kind}", exception.Kind);
            return Outcome<BuiltDraft>.Fail(ErrorCodes.ModelFailed, exception.Kind.ToString());
        }

        return Outcome<BuiltDraft>.Ok(await RenderAsync(request.Order, composed, cancellationToken));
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

    private async Task<BuiltDraft> RenderAsync(Order order, ComposedLetter composed, CancellationToken cancellationToken)
    {
        var letter = new LetterContent
        {
            Sender = order.Sender,
            Recipient = order.Recipient,
            Place = order.Place,
            Subject = composed.Subject,
            Salutation = composed.Salutation,
            Body = parser.Parse(composed.Body),
            Closing = composed.Closing,
            SignatureName = order.Signature,
        };
        var document = renderer.Render(letter);

        var draft = new Draft
        {
            Id = Guid.NewGuid(),
            State = DraftState.AwaitingRelease,
            CreatedUtc = time.GetUtcNow().UtcDateTime,
            ComposedBy = composed.ComposedBy,
            ComposeWarning = composed.Warning,
            Subject = composed.Subject,
            Salutation = composed.Salutation,
            Closing = composed.Closing,
            Body = composed.Body,
        };
        var stored = new List<DraftFile> { await StoreAsync(draft.Id, DraftFileKind.Docx, document, FileExtensions.Docx, cancellationToken) };

        try
        {
            var pdf = await previewConverter.ConvertToPdfAsync(document, cancellationToken);
            stored.Add(await StoreAsync(draft.Id, DraftFileKind.PdfPreview, pdf, FileExtensions.Pdf, cancellationToken));
            draft.PreviewAvailable = true;
        }
        catch (PreviewConversionException exception)
        {
            logger.LogWarning("The preview of a draft could not be made: {Reason}", exception.Message);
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
