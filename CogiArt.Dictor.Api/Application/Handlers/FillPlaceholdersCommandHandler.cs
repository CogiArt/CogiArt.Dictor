// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Puts the owner's values in place of placeholders of a draft and makes its files again through the normal render path, without any
/// model: notFound for an unknown draft, notFillable when it does not await release (or changed meanwhile), hashMismatch when the
/// shown SHA-256 is not the one of its file, placeholderValueInvalid when a placeholder is not open or a value is not acceptable
/// (<see cref="PlaceholderFill"/>), senderUnavailable when the sender, place or signature of the letter came from the house and the house no
/// longer gives it (nothing is replaced). The draft keeps its id and round and is marked insertedValues; its files are replaced in one transaction, the old ones are
/// deleted from disk after the commit, the new ones when the draft could not be stored. A failed render is logged by its exception type
/// only and rethrown without its message, because a validation message could quote document text. The values stay only in the draft; the log
/// names the draft id and the refusal code, never a value or a placeholder.
/// </summary>
/// <param name="drafts">Reads the draft and replaces its content</param>
/// <param name="profiles">Reads the owner's details for the render</param>
/// <param name="pipeline">Makes the files again</param>
/// <param name="files">Deletes the replaced files</param>
/// <param name="logger">Records fills and refusals (ids and codes only)</param>
public sealed class FillPlaceholdersCommandHandler(
    IDraftRepository drafts,
    IOwnerProfileRepository profiles,
    DraftPipeline pipeline,
    IFileStore files,
    ILogger<FillPlaceholdersCommandHandler> logger)
    : IRequestHandler<FillPlaceholdersCommand, Outcome<DraftResponse>>
{
    public async Task<Outcome<DraftResponse>> Handle(FillPlaceholdersCommand request, CancellationToken cancellationToken)
    {
        var outcome = await FillAsync(request, cancellationToken);
        if (outcome.Succeeded)
        {
            logger.LogInformation("Placeholders of draft {DraftId} filled in", request.DraftId);
        }
        else
        {
            logger.LogWarning("Filling in placeholders of draft {DraftId} refused: {Code}", request.DraftId, outcome.ErrorCode);
        }

        return outcome;
    }

    private async Task<Outcome<DraftResponse>> FillAsync(FillPlaceholdersCommand request, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(request.DraftId, cancellationToken);
        if (draft is null)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotFound);
        }

        if (draft.State != DraftState.AwaitingRelease)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotFillable);
        }

        var document = await drafts.FindFileAsync(draft.Id, DraftFiles.PrimaryKind(draft.Format), cancellationToken)
            ?? throw new InvalidOperationException("A draft has no primary file.");
        if (!Sha256Hex.Matches(document.Sha256, request.Sha256))
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.HashMismatch);
        }

        var profile = await profiles.GetAsync(cancellationToken);
        var plan = PlaceholderFill.Plan(draft, request.Values, profile.Language);
        if (plan is null)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.PlaceholderValueInvalid);
        }

        BuiltDraft built;
        try
        {
            built = await pipeline.RebuildAsync(draft.Id, plan, profile, cancellationToken);
        }
        catch (SenderUnavailableException)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.SenderUnavailable);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError("Making the files of draft {DraftId} again failed: {Kind}", draft.Id, exception.GetType().Name);
            throw new InvalidOperationException("The files of a draft with filled-in placeholders could not be made.");
        }
        List<string>? replacedKeys;
        try
        {
            replacedKeys = await drafts.TryReplaceContentAsync(draft, built, cancellationToken);
        }
        catch
        {
            pipeline.DeleteFiles(built);
            throw;
        }

        if (replacedKeys is null)
        {
            pipeline.DeleteFiles(built);
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotFillable);
        }

        foreach (var key in replacedKeys)
        {
            try
            {
                files.Delete(key);
            }
            catch (IOException)
            {
                logger.LogWarning("A replaced file of draft {DraftId} could not be deleted", draft.Id);
            }
        }

        draft.Subject = built.Draft.Subject;
        draft.FieldsJson = built.Draft.FieldsJson;
        draft.Body = built.Draft.Body;
        draft.PreviewAvailable = built.Draft.PreviewAvailable;
        draft.InsertedValues = true;
        var primary = built.Files.Single(file => file.Kind == DraftFiles.PrimaryKind(draft.Format));
        return Outcome<DraftResponse>.Ok(OrderResponses.ToDraft(draft, primary, null));
    }
}
