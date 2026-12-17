// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Lists every MCP access token, newest first, revoked and expired ones included; never the token string or its hash.
/// </summary>
public sealed record ListMcpTokensQuery : IRequest<IReadOnlyList<McpTokenSummary>>;
