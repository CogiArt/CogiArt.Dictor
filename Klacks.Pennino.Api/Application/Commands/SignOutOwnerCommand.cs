// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Ends the session of this browser on the server.
/// </summary>
/// <param name="SessionId">The row id of the session of the request</param>
public sealed record SignOutOwnerCommand(Guid SessionId) : IRequest;
