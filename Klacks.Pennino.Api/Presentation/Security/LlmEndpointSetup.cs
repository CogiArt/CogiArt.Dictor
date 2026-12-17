// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.Llm;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Maps the LLM area of Klacks.Common (<c>api/llm/providers</c>, <c>models</c>, <c>models/sync</c>, <c>models/sync-log</c>,
/// <c>administration</c>, <c>tasks</c>). Every endpoint kind (Read, Write, SecretWrite, Destructive) needs the owner session, reads
/// included: Pennino has one owner and no restricted session, and an MCP token never counts as the session. Writes are in addition
/// covered by the request guard header (<c>RequestGuardMiddleware</c>), like every other write of Pennino.
/// </summary>
public static class LlmEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapPenninoLlm(this IEndpointRouteBuilder app) =>
        app.MapKlacksCommonLlm(RequireOwnerSession);

    private static void RequireOwnerSession(IEndpointConventionBuilder endpoint, KcEndpointKind kind) =>
        endpoint.RequireAuthorization();
}
