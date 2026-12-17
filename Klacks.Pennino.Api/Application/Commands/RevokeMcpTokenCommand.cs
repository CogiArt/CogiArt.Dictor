// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Revokes an MCP access token; it is refused from the next request on. True when the token exists (also when it was revoked before).
/// </summary>
/// <param name="TokenId">The token id</param>
public sealed record RevokeMcpTokenCommand(Guid TokenId) : IRequest<bool>;
