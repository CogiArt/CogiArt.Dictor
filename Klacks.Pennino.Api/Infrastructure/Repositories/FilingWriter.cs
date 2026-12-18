// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// The filer. Stores a copy of the released bytes (Word or Markdown) on disk first, then in one transaction marks the order released (this locks the
/// order row, like a revision does), marks the draft released only while it still awaits release, and inserts the filing. When a
/// condition fails or the save throws, the transaction is rolled back and the copy deleted. Bytes without the stored SHA-256 of the
/// draft's primary file are refused.
/// </summary>
/// <param name="context">Database context of the current scope</param>
/// <param name="files">Keeps the copy</param>
public sealed class FilingWriter(PenninoDbContext context, IFileStore files) : IFilingWriter
{
    public async Task<Guid?> FileAsync(
        Draft draft, DraftFile document, byte[] storedBytes, string fileName, DateTime filedUtc, CancellationToken cancellationToken)
    {
        if (document.DraftId != draft.Id || document.Kind != DraftFiles.PrimaryKind(draft.Format) || Sha256Hex.Of(storedBytes) != document.Sha256)
        {
            throw new InvalidOperationException("Only the stored bytes of the draft's primary file can be filed.");
        }

        var storageKey = await files.SaveAsync(storedBytes, DraftFiles.ExtensionOf(document.Kind), cancellationToken);
        try
        {
            var filingId = await InsertAsync(draft, document, storageKey, fileName, filedUtc, cancellationToken);
            if (filingId is null)
            {
                files.Delete(storageKey);
            }

            return filingId;
        }
        catch
        {
            files.Delete(storageKey);
            throw;
        }
    }

    private async Task<Guid?> InsertAsync(
        Draft draft, DraftFile document, string storageKey, string fileName, DateTime filedUtc, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var orderUpdated = await context.Orders
            .Where(order => order.Id == draft.OrderId && order.State != OrderState.Released)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.State, OrderState.Released), cancellationToken);
        var draftUpdated = orderUpdated == 1
            ? await context.Drafts
                .Where(stored => stored.Id == draft.Id
                    && stored.State == DraftState.AwaitingRelease
                    && context.DraftFiles.Any(file => file.Id == document.Id && file.DraftId == draft.Id))
                .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.State, DraftState.Released), cancellationToken)
            : 0;
        if (draftUpdated == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var filing = new Filing
        {
            Id = Guid.NewGuid(),
            DraftId = draft.Id,
            Sha256 = document.Sha256,
            SizeBytes = document.SizeBytes,
            FileName = fileName,
            FiledUtc = filedUtc,
            StorageKey = storageKey,
        };
        context.Filings.Add(filing);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        context.ChangeTracker.Clear();
        return filing.Id;
    }
}
