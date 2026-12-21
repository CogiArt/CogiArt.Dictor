// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Lists the released letters, newest first.
/// </summary>
/// <param name="filings">Reads the filings</param>
public sealed class GetFilingsQueryHandler(IFilingReader filings) : IRequestHandler<GetFilingsQuery, IReadOnlyList<FilingResponse>>
{
    public async Task<IReadOnlyList<FilingResponse>> Handle(GetFilingsQuery request, CancellationToken cancellationToken) =>
        (await filings.ListAsync(cancellationToken)).Select(OrderResponses.ToFiling).ToList();
}
