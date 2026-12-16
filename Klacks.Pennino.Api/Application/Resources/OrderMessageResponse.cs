// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The owner's text of one round, verbatim.
/// </summary>
public sealed record OrderMessageResponse(int Round, string Text, DateTime CreatedUtc);
