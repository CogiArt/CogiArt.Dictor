// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Creates an MCP access token for an external AI tool. The answer carries the token string once.
/// </summary>
/// <param name="Label">The owner's name for the token (1 to 60 characters, no control character)</param>
/// <param name="Visibility">Which orders the token may see</param>
public sealed record CreateMcpTokenCommand(string? Label, McpVisibility Visibility) : IRequest<Outcome<McpTokenCreated>>
{
    public override string ToString() => nameof(CreateMcpTokenCommand);
}
