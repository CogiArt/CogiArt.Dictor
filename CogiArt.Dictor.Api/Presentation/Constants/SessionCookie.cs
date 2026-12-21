// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Presentation.Constants;

/// <summary>
/// The base name of the owner session cookie of the Auth area of CogiArt.Common. Dictor listens on plain http on loopback in the local
/// mode, so the name has no <c>__Host-</c> prefix there (the library adds it in the server mode).
/// </summary>
public static class SessionCookie
{
    public const string Name = "dictor_session";
}
