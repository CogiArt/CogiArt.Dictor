// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Commands;

/// <summary>
/// Saves the owner's own details; a missing value is stored empty, a missing language or country as the default.
/// </summary>
public sealed record SaveProfileCommand(string? Sender, string? Place, string? Country, string? Signature, string? Language) : IRequest<Outcome<ProfileResponse>>
{
    public override string ToString() => nameof(SaveProfileCommand);
}
