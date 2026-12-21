// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// Maps the LLM area of CogiArt.Common (<c>api/llm/providers</c>, <c>models</c>, <c>models/sync</c>, <c>models/sync-log</c>,
/// <c>administration</c>, <c>tasks</c>). Every endpoint kind (Read, Write, SecretWrite, Destructive) needs the owner session (<see
/// cref="OwnerSessionPolicy"/>, cookie scheme pinned), reads included: Dictor has one owner and no restricted session, and an MCP token
/// never counts as the session. Writes are in addition covered by the request guard header (<c>RequestGuardMiddleware</c>), like every
/// other write of Dictor.
/// </summary>
public static class LlmEndpointSetup
{
    /// <param name="app">The application whose routes receive the endpoints</param>
    public static IEndpointRouteBuilder MapDictorLlm(this IEndpointRouteBuilder app) =>
        app.MapCogiArtCommonLlm(OwnerSessionPolicy.Require);
}
