// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of the connection test: ok, or the fixed kind of the failure. Never the provider's text or the key.
/// </summary>
public sealed record LlmTestResponse(bool Ok, LlmFailureKind? Error);
