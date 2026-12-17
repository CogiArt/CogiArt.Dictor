// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The owner's own details of <c>GET/PUT api/settings/profile</c>.
/// </summary>
public sealed record ProfileResponse(string Sender, string Place, string Signature, string Language);
