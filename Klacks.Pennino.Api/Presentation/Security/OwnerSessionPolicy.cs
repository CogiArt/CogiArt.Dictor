// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// The named policy of the owner session: the cookie scheme pinned and an authenticated principal. Endpoints that are mapped with an
/// explicit authorization (the areas of Klacks.Common) use it instead of the bare default policy, so they never depend on which scheme
/// is the default; an MCP token never counts there. <see cref="Require"/> is the endpoint convention for every endpoint kind.
/// </summary>
public static class OwnerSessionPolicy
{
    public const string Name = "PenninoOwnerSession";

    public static AuthorizationPolicy Build() =>
        new AuthorizationPolicyBuilder(CookieAuthenticationDefaults.AuthenticationScheme).RequireAuthenticatedUser().Build();

    /// <param name="endpoint">The endpoint that needs the owner session</param>
    /// <param name="kind">The endpoint kind of Klacks.Common; every kind needs the same session</param>
    public static void Require(IEndpointConventionBuilder endpoint, KcEndpointKind kind) => endpoint.RequireAuthorization(Name);
}
