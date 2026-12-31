// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Confirm;
using CogiArt.Common.Api.Preferences;
using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Confirm;

/// <summary>
/// What the owner confirms in a window of Dictor's own: the release of a draft (<c>draft-{draft id}</c>), which goes through the release
/// command bound to the SHA-256 of the shown file, and the consent that values typed in go to the model with the next revision
/// (<c>values-{order id}</c>), which <see cref="InsertedValuesConsents"/> keeps for exactly the shown content. The version is the whole
/// content (<see cref="DraftVersion"/>), read again before anything happens. The fixed words come first, the text of the draft last, so
/// a text cannot pass for a word of Dictor.
/// </summary>
/// <param name="drafts">Reads the draft and its file</param>
/// <param name="orders">Reads the order of a consent</param>
/// <param name="mediator">Runs the release command</param>
/// <param name="consents">Keeps the consent</param>
/// <param name="shownLanguage">Names the UI language of the page</param>
/// <param name="preferences">Names the UI language of the owner where the page names none</param>
public sealed class DictorConfirmSource(
    IDraftRepository drafts,
    IOrderRepository orders,
    IMediator mediator,
    InsertedValuesConsents consents,
    KcConfirmLanguage shownLanguage,
    OwnerPreferenceService preferences)
    : IKcConfirmSource
{
    public const string DraftPrefix = "draft-";
    public const string ValuesPrefix = "values-";
    private const string IdFormat = "D";

    public async Task<KcConfirmation?> FindAsync(string reference, CancellationToken cancellationToken)
    {
        if (IdOf(reference, DraftPrefix) is { } draftId)
        {
            return await FindReleaseAsync(draftId, cancellationToken) is { } release ? release.Shown : null;
        }

        return IdOf(reference, ValuesPrefix) is { } orderId ? await FindConsentAsync(orderId, cancellationToken) : null;
    }

    public async Task<KcConfirmResult> ConfirmAsync(string reference, KcConfirmation shown, CancellationToken cancellationToken)
    {
        if (IdOf(reference, DraftPrefix) is { } draftId)
        {
            return await ReleaseAsync(draftId, shown, cancellationToken);
        }

        if (IdOf(reference, ValuesPrefix) is not { } orderId || await FindConsentAsync(orderId, cancellationToken) is not { } current)
        {
            return KcConfirmResult.Gone;
        }

        if (current != shown)
        {
            return KcConfirmResult.Changed;
        }

        consents.Give(orderId, current.Version);
        return KcConfirmResult.Done;
    }

    private async Task<KcConfirmResult> ReleaseAsync(Guid draftId, KcConfirmation shown, CancellationToken cancellationToken)
    {
        if (await FindReleaseAsync(draftId, cancellationToken) is not { } current)
        {
            return KcConfirmResult.Gone;
        }

        if (current.Shown != shown)
        {
            return KcConfirmResult.Changed;
        }

        // The release compares the hash again, and files only while the draft still has this file: a change of the content replaces it.
        var outcome = await mediator.Send(new ReleaseDraftCommand(draftId, current.Sha256), cancellationToken);
        return outcome.Succeeded ? KcConfirmResult.Done
            : outcome.ErrorCode == ErrorCodes.HashMismatch ? KcConfirmResult.Changed
            : KcConfirmResult.Gone;
    }

    private async Task<(KcConfirmation Shown, string Sha256)?> FindReleaseAsync(Guid draftId, CancellationToken cancellationToken)
    {
        if (await drafts.FindAsync(draftId, cancellationToken) is not { State: DraftState.AwaitingRelease } draft
            || await drafts.FindFileAsync(draftId, DraftFiles.PrimaryKind(draft.Format), cancellationToken) is not { } file)
        {
            return null;
        }

        var texts = await TextsAsync(cancellationToken);
        var fields = DraftFieldsJson.Read(draft.FieldsJson);
        var placeholders = DraftPlaceholders.Find(draft.Subject, fields, draft.Body);
        var left = placeholders.Count == 0 ? null : $"{texts.PlaceholdersLeft} {string.Join(", ", placeholders)}";
        var text = Paragraphs(texts.ReleaseNote, left, ContentOf(draft, fields, texts));
        return (new KcConfirmation(texts.ReleaseTitle, text, DraftVersion.Of(draft, file.Sha256)), file.Sha256);
    }

    private async Task<KcConfirmation?> FindConsentAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(orderId, cancellationToken) is not { Verbatim: false } order || order.State == OrderState.Released
            || (await drafts.ListByOrderAsync(orderId, cancellationToken)).LastOrDefault() is not { InsertedValues: true } draft)
        {
            return null;
        }

        var texts = await TextsAsync(cancellationToken);
        var text = Paragraphs(texts.ValuesNote, ContentOf(draft, DraftFieldsJson.Read(draft.FieldsJson), texts));
        return new KcConfirmation(texts.ValuesTitle, text, DraftVersion.Of(draft));
    }

    private static string ContentOf(Draft draft, DraftFields fields, ConfirmTexts texts) =>
        SafeText.Clean(Paragraphs(
            $"{texts.Subject}: {draft.Subject}",
            string.IsNullOrWhiteSpace(fields.Recipient) ? null : $"{texts.Recipient}:\n{fields.Recipient}",
            DraftContentText.Of(draft, fields, texts) is { Length: > 0 } content ? $"{texts.Content}:\n{content}" : null));

    private static string Paragraphs(params string?[] parts) => string.Join("\n\n", parts.Where(part => part is not null));

    private async Task<ConfirmTexts> TextsAsync(CancellationToken cancellationToken) =>
        ConfirmTexts.Of(shownLanguage.Value ?? (await preferences.GetAsync(cancellationToken)).Language);

    private static Guid? IdOf(string reference, string prefix) =>
        reference.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(reference.AsSpan(prefix.Length), IdFormat, out var id)
            ? id
            : null;
}
