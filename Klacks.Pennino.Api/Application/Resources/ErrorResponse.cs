// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The body of a refused request.
/// </summary>
/// <param name="Code">One of the <see cref="Constants.ErrorCodes"/></param>
public sealed record ErrorResponse(string Code);
