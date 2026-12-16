// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Signs the owner in with the password.
/// </summary>
/// <param name="Password">The password as typed</param>
/// <param name="ReplacedSessionId">The session of the still valid cookie the request came with; null without one</param>
public sealed record LoginOwnerCommand(string Password, Guid? ReplacedSessionId) : IRequest<OwnerLoginOutcome>
{
    public override string ToString() => nameof(LoginOwnerCommand);
}
