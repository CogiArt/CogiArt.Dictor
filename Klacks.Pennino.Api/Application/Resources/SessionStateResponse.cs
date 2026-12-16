// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET api/session</c>.
/// </summary>
/// <param name="SetupDone">True when the owner exists</param>
/// <param name="SignedIn">True when the request carries a valid session</param>
public sealed record SessionStateResponse(bool SetupDone, bool SignedIn);
