// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.AspNetCore.Authorization;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// The owner session must not be restricted by a recovery-code sign-in, unless the route allows such a session; checked by
/// <see cref="UnrestrictedOwnerSessionHandler"/>.
/// </summary>
public sealed class UnrestrictedOwnerSessionRequirement : IAuthorizationRequirement
{
    public static readonly UnrestrictedOwnerSessionRequirement Instance = new();

    private UnrestrictedOwnerSessionRequirement()
    {
    }
}
