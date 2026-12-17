// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The body of a refused request.
/// </summary>
/// <param name="Code">One of the <see cref="Constants.ErrorCodes"/></param>
/// <param name="Reason">For modelFailed the kind of the failure (for example <c>Unauthorized</c>); for a refused attachment its shown file name; null otherwise</param>
public sealed record ErrorResponse(string Code, string? Reason = null);
