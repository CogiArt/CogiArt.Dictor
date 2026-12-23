// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Reads filings with the order, subject, file format, template and body of their draft.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class FilingReader(DictorDbContext context) : IFilingReader
{
    public async Task<List<FilingView>> ListAsync(CancellationToken cancellationToken) =>
        (await Views(context.Filings.AsNoTracking()).ToListAsync(cancellationToken))
            .OrderByDescending(view => view.Filing.FiledUtc)
            .ToList();

    public Task<FilingView?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Views(context.Filings.AsNoTracking().Where(filing => filing.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<Guid?> FindIdByDraftAsync(Guid draftId, CancellationToken cancellationToken) =>
        await context.Filings.AsNoTracking()
            .Where(filing => filing.DraftId == draftId)
            .Select(filing => (Guid?)filing.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<FilingView> Views(IQueryable<Filing> filings) =>
        filings.Join(
            context.Drafts.AsNoTracking(),
            filing => filing.DraftId,
            draft => draft.Id,
            (filing, draft) => new FilingView(filing, draft.OrderId, draft.Subject, draft.Format, draft.TemplateKey, draft.Body));
}
