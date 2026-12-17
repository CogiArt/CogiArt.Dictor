// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Preferences;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Maps the display preferences of Klacks.Common (<c>GET api/preferences</c>, <c>PUT api/preferences/theme</c>,
/// <c>PUT api/preferences/language</c>). Every endpoint kind needs the owner session (<see cref="OwnerSessionPolicy"/>, cookie scheme pinned),
/// reads included; writes are in addition covered by the request guard header (<c>RequestGuardMiddleware</c>), like every other write of
/// Pennino.
/// </summary>
public static class PreferenceEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapPenninoPreferences(this IEndpointRouteBuilder app) =>
        app.MapKlacksCommonPreferences(OwnerSessionPolicy.Require);
}
