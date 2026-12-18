// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of the shell's busy check before it quits Pennino.
/// </summary>
/// <param name="Busy">True while a writing round runs</param>
public sealed record InstanceBusyResponse(bool Busy);
