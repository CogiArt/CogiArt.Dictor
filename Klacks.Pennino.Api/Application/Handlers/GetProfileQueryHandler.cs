// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Reads the owner's own details (empty details in the default language when none are stored).
/// </summary>
/// <param name="profiles">Reads the details</param>
public sealed class GetProfileQueryHandler(IOwnerProfileRepository profiles) : IRequestHandler<GetProfileQuery, ProfileResponse>
{
    public async Task<ProfileResponse> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetAsync(cancellationToken);
        return new ProfileResponse(profile.Sender, profile.Place, profile.Signature, profile.Language);
    }
}
