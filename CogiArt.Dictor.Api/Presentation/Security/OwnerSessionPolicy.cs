// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Core;
using Microsoft.AspNetCore.Authorization;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// The policy of the owner session of the Auth area of CogiArt.Common: its cookie scheme pinned, an authenticated principal and the
/// recovery restriction (<see cref="UnrestrictedOwnerSessionRequirement"/>: a session opened with a recovery code passes only routes
/// marked as allowed). It is the fallback policy of every Dictor controller and, by name, the policy of the library areas, so no route
/// depends on which scheme is the default; an MCP token never counts. <see cref="Require"/> is the endpoint convention for every
/// endpoint kind of the library areas.
/// </summary>
public static class OwnerSessionPolicy
{
    public const string Name = "DictorOwnerSession";

    public static AuthorizationPolicy Build() =>
        new AuthorizationPolicyBuilder(KcAuthOptions.DefaultSchemeName)
            .RequireAuthenticatedUser()
            .AddRequirements(UnrestrictedOwnerSessionRequirement.Instance)
            .Build();

    /// <param name="endpoint">The endpoint that needs the owner session</param>
    /// <param name="kind">The endpoint kind of CogiArt.Common; every kind needs the same session</param>
    public static void Require(IEndpointConventionBuilder endpoint, KcEndpointKind kind) => endpoint.RequireAuthorization(Name);
}
