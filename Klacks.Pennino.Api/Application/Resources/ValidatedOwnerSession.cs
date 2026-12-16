// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The session a request was validated against.
/// </summary>
/// <param name="Id">The row id of the session (sign-out of this browser)</param>
/// <param name="AuthenticatedUtc">The last real sign-in of the session</param>
public sealed record ValidatedOwnerSession(Guid Id, DateTime AuthenticatedUtc);
