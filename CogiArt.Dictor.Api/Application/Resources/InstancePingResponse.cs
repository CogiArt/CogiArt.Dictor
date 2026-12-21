// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// The answer of the identity ping.
/// </summary>
/// <param name="Proof">Lower-case hex HMAC-SHA256 of the shell's nonce under the instance secret</param>
public sealed record InstancePingResponse(string Proof);
