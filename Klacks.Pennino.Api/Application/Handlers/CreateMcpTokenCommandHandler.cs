// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Creates an MCP access token. The label is trimmed and must be one to <see cref="FieldLimits.McpLabelLength"/> characters without a
/// control or format character (labelInvalid); at most <see cref="McpDefaults.MaxActiveTokens"/> tokens may be active, checked and
/// stored in one atomic step of the repository (tooManyTokens). The token lives <see cref="McpDefaults.TokenLifetimeDays"/> days.
/// Only its hash is stored; the string is in the answer once.
/// </summary>
/// <param name="tokens">Stores the token and counts the active ones</param>
/// <param name="time">Names the time of creation</param>
public sealed class CreateMcpTokenCommandHandler(IMcpTokenRepository tokens, TimeProvider time)
    : IRequestHandler<CreateMcpTokenCommand, Outcome<McpTokenCreated>>
{
    public async Task<Outcome<McpTokenCreated>> Handle(CreateMcpTokenCommand request, CancellationToken cancellationToken)
    {
        var label = request.Label?.Trim() ?? string.Empty;
        if (label.Length is 0 or > FieldLimits.McpLabelLength || SafeText.ForLog(label) != label)
        {
            return Outcome<McpTokenCreated>.Fail(ErrorCodes.LabelInvalid);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var generated = McpTokenGenerator.Generate();
        var token = new McpAccessToken
        {
            Id = Guid.NewGuid(),
            Label = label,
            TokenHash = generated.Hash,
            DisplaySuffix = generated.DisplaySuffix,
            Visibility = request.Visibility,
            CreatedUtc = now,
            ExpiresUtc = now.AddDays(McpDefaults.TokenLifetimeDays),
        };
        if (!await tokens.AddWithinLimitAsync(token, McpDefaults.MaxActiveTokens, now, cancellationToken))
        {
            return Outcome<McpTokenCreated>.Fail(ErrorCodes.TooManyTokens);
        }

        return Outcome<McpTokenCreated>.Ok(new McpTokenCreated(
            token.Id, token.Label, token.DisplaySuffix, token.Visibility, token.CreatedUtc, token.ExpiresUtc, generated.PlainKey));
    }
}
