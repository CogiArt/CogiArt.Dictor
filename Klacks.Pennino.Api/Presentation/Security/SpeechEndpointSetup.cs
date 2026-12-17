// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.Speech;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Maps the speech area of Klacks.Common (<c>api/speech/settings</c>, <c>status</c>, <c>transcribe</c>, <c>glossary</c>). Every
/// endpoint kind (Read, Write, SecretWrite, Destructive) needs the owner session: Pennino has one owner and no restricted session, so
/// a destructive write needs nothing more. Writes are in addition covered by the request guard header (<c>RequestGuardMiddleware</c>).
/// </summary>
public static class SpeechEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapPenninoSpeech(this IEndpointRouteBuilder app) =>
        app.MapKlacksCommonSpeech(RequireOwnerSession);

    private static void RequireOwnerSession(IEndpointConventionBuilder endpoint, KcEndpointKind kind) =>
        endpoint.RequireAuthorization();
}
