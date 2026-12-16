// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Asks whether the first-start setup is done and whether the caller is signed in.
/// </summary>
/// <param name="IsAuthenticated">True when the request carries a valid session cookie</param>
public sealed record GetSessionStateQuery(bool IsAuthenticated) : IRequest<SessionStateResponse>;
