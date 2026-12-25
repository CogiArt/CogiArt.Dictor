// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AppLink;
using CogiArt.Common.Api.AppLink.Linked;
using CogiArt.Common.Api.AppLink.SignIn.Linked;
using CogiArt.Common.Api.Auth;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// Maps the linked side of AppLink (<c>api/app-link/source</c>, <c>preview</c>, <c>apply</c>, <c>refresh</c>, <c>adopt</c>). Every
/// endpoint needs the owner session (<see cref="OwnerSessionPolicy"/>, cookie scheme pinned); connecting, applying and adopting, which
/// decide where prompts may go, also need a fresh sign-in of the library's Auth area, so the page has to offer the step-up as it does
/// for MCP tokens. The shared sign-in (<c>api/app-link/sign-in/start</c>, <c>finish</c> and the read of the source's name,
/// <c>sign-in/source</c>) is anonymous, since there is no session yet: what keeps foreign pages from the writes is Dictor's request
/// guard, which checks every write on every path, so no convention is attached here. The list of the other apps (<c>sign-in/apps</c>)
/// asks for the session itself.
/// </summary>
public static class AppLinkEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapDictorAppLink(this IEndpointRouteBuilder app) =>
        app.MapCogiArtCommonAppLinkLinked(
                KcAuthOptions.DefaultSchemeName, KcAppLinkFreshSignIn.LibraryAuth, OwnerSessionPolicy.Require)
            .MapCogiArtCommonSignInLinked((_, _) => { });
}
