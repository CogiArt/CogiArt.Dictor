// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Saves the owner's own details; a missing value is stored empty, a missing language or country as the default.
/// </summary>
public sealed record SaveProfileCommand(string? Sender, string? Place, string? Country, string? Signature, string? Language) : IRequest<Outcome<ProfileResponse>>
{
    public override string ToString() => nameof(SaveProfileCommand);
}
