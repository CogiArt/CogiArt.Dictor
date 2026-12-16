// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Creates the owner on first start and signs the browser in.
/// </summary>
/// <param name="Password">The chosen owner password, already checked for its length</param>
public sealed record SetupOwnerCommand(string Password) : IRequest<SetupOwnerOutcome>
{
    public override string ToString() => nameof(SetupOwnerCommand);
}
