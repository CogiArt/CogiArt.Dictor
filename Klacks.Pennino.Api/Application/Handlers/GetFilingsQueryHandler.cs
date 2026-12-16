// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Lists the released letters, newest first.
/// </summary>
/// <param name="filings">Reads the filings</param>
public sealed class GetFilingsQueryHandler(IFilingReader filings) : IRequestHandler<GetFilingsQuery, IReadOnlyList<FilingResponse>>
{
    public async Task<IReadOnlyList<FilingResponse>> Handle(GetFilingsQuery request, CancellationToken cancellationToken) =>
        (await filings.ListAsync(cancellationToken)).Select(OrderResponses.ToFiling).ToList();
}
