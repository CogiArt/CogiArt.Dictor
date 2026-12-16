// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Tells the sign-in page whether the first-start setup is done and whether the caller is signed in.
/// </summary>
/// <param name="repository">Reads the owner row</param>
public sealed class GetSessionStateQueryHandler(IOwnerAccountRepository repository)
    : IRequestHandler<GetSessionStateQuery, SessionStateResponse>
{
    public async Task<SessionStateResponse> Handle(GetSessionStateQuery request, CancellationToken cancellationToken)
    {
        var owner = await repository.FindAsync(cancellationToken);
        return new SessionStateResponse(owner is not null, owner is not null && request.IsAuthenticated);
    }
}
