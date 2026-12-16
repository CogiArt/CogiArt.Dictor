// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Constants;

/// <summary>
/// The owner session cookie. Pennino listens on plain http on loopback, so the name has no <c>__Host-</c> prefix (that prefix requires
/// the Secure flag). The cookie carries only the random session id as the claim <see cref="SessionIdClaimType"/>; the server-side
/// session row decides about its validity.
/// </summary>
public static class SessionCookie
{
    public const string Name = "pennino_session";
    public const string Path = "/";
    public const string SessionIdClaimType = "pennino:sid";
    public const string OwnerName = "owner";
}
