// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AppLink;
using CogiArt.Common.Api.AppLink.Linked;
using CogiArt.Common.Api.Auth;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// Maps the linked side of AppLink (<c>api/app-link/source</c>, <c>preview</c>, <c>apply</c>, <c>refresh</c>). Every endpoint needs the
/// owner session (<see cref="OwnerSessionPolicy"/>, cookie scheme pinned); connecting and applying, which decide where prompts may go,
/// also need a fresh sign-in of the library's Auth area, so the page has to offer the step-up as it does for MCP tokens.
/// </summary>
public static class AppLinkEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapDictorAppLink(this IEndpointRouteBuilder app) =>
        app.MapCogiArtCommonAppLinkLinked(
            KcAuthOptions.DefaultSchemeName, KcAppLinkFreshSignIn.LibraryAuth, OwnerSessionPolicy.Require);
}
