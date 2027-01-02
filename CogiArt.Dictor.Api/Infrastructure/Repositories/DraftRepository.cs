// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Reads drafts and their files and discards a draft with one conditional update, so a discard never overwrites a release or a
/// revision that came first. Replaces the content and files of a draft awaiting release the same way (filled-in placeholders) and marks
/// it as holding inserted values; that transaction locks the order row first, like a round or a release, so a fill and a round that
/// meet wait for each other instead of deadlocking, and the round that comes second sees the change. Lists
/// the files of dropped drafts that nothing else names any more.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class DraftRepository(DictorDbContext context) : IDraftRepository
{
    private const int MailStartLength = 1000;

    public Task<Draft?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Drafts.AsNoTracking().FirstOrDefaultAsync(draft => draft.Id == id, cancellationToken);

    public Task<List<Draft>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.Drafts.AsNoTracking().Where(draft => draft.OrderId == orderId).OrderBy(draft => draft.Round).ToListAsync(cancellationToken);

    public async Task<Dictionary<Guid, Draft>> LatestByOrderAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken)
    {
        var drafts = await context.Drafts.AsNoTracking()
            .Where(draft => orderIds.Contains(draft.OrderId))
            .ToListAsync(cancellationToken);
        return drafts
            .GroupBy(draft => draft.OrderId)
            .ToDictionary(group => group.Key, group => group.MaxBy(draft => draft.Round)!);
    }

    public async Task<IReadOnlyList<string>> ListRecipientsAsync(CancellationToken cancellationToken)
    {
        var drafts = await context.Drafts.AsNoTracking()
            .Where(draft => draft.TemplateKey == TemplateKeys.Letter || draft.TemplateKey == TemplateKeys.Offer || draft.TemplateKey == TemplateKeys.Markdown)
            .OrderBy(draft => draft.CreatedUtc)
            .ThenBy(draft => draft.Id)
            .Select(draft => new
            {
                draft.FieldsJson,
                MailStart = draft.TemplateKey == TemplateKeys.Markdown ? draft.Body.Substring(0, MailStartLength) : null,
            })
            .ToListAsync(cancellationToken);
        return drafts
            .SelectMany(draft => draft.MailStart is { } start ? SalutationName.AddressedInMail(start) : [DraftFieldsJson.Read(draft.FieldsJson).Recipient])
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public Task<DraftFile?> FindFileAsync(Guid draftId, DraftFileKind kind, CancellationToken cancellationToken) =>
        context.DraftFiles.AsNoTracking().FirstOrDefaultAsync(file => file.DraftId == draftId && file.Kind == kind, cancellationToken);

    public async Task<bool> TryDiscardAsync(Guid id, CancellationToken cancellationToken) =>
        await context.Drafts
            .Where(draft => draft.Id == id && draft.State == DraftState.AwaitingRelease)
            .ExecuteUpdateAsync(setters => setters.SetProperty(draft => draft.State, DraftState.Discarded), cancellationToken) == 1;

    public async Task<List<string>?> TryReplaceContentAsync(Draft read, BuiltDraft rebuilt, CancellationToken cancellationToken)
    {
        var draft = rebuilt.Draft;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Orders
            .Where(order => order.Id == read.OrderId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.CurrentRound, order => order.CurrentRound), cancellationToken);
        var updated = await context.Drafts
            .Where(stored => stored.Id == read.Id
                && stored.State == DraftState.AwaitingRelease
                && stored.FieldsJson == read.FieldsJson
                && stored.Body == read.Body)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(stored => stored.Subject, draft.Subject)
                    .SetProperty(stored => stored.FieldsJson, draft.FieldsJson)
                    .SetProperty(stored => stored.Body, draft.Body)
                    .SetProperty(stored => stored.PreviewAvailable, draft.PreviewAvailable)
                    .SetProperty(stored => stored.InsertedValues, true),
                cancellationToken);
        if (updated != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        if (!string.Equals(read.Subject, draft.Subject, StringComparison.Ordinal))
        {
            await context.Orders
                .Where(order => order.Id == read.OrderId && order.Subject == read.Subject)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Subject, draft.Subject), cancellationToken);
        }

        var replacedKeys = await context.DraftFiles.AsNoTracking()
            .Where(file => file.DraftId == read.Id)
            .Select(file => file.StorageKey)
            .ToListAsync(cancellationToken);
        await context.DraftFiles.Where(file => file.DraftId == read.Id).ExecuteDeleteAsync(cancellationToken);
        context.DraftFiles.AddRange(rebuilt.Files);
        await context.SaveChangesAsync(CancellationToken.None);
        await transaction.CommitAsync(CancellationToken.None);
        context.ChangeTracker.Clear();
        return replacedKeys;
    }

    public async Task<List<string>> ListDroppedFileKeysAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var dropped = await context.DraftFiles.AsNoTracking()
            .Where(file => context.Drafts.Any(draft => draft.Id == file.DraftId
                && draft.OrderId == orderId
                && (draft.State == DraftState.Discarded || draft.State == DraftState.Superseded)))
            .Select(file => file.StorageKey)
            .ToListAsync(cancellationToken);
        if (dropped.Count == 0)
        {
            return dropped;
        }

        var kept = await context.Filings.AsNoTracking().Where(filing => dropped.Contains(filing.StorageKey)).Select(filing => filing.StorageKey)
            .Union(context.DraftFiles.AsNoTracking()
                .Where(file => dropped.Contains(file.StorageKey)
                    && context.Drafts.Any(draft => draft.Id == file.DraftId
                        && (draft.State == DraftState.AwaitingRelease || draft.State == DraftState.Released)))
                .Select(file => file.StorageKey))
            .ToListAsync(cancellationToken);
        return dropped.Except(kept, StringComparer.Ordinal).ToList();
    }
}
