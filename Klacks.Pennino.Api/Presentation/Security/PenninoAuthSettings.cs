// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Auth;
using Klacks.Pennino.Api.Presentation.Constants;

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Pennino's settings of the Auth area of Klacks.Common (owner sign-in, sessions, persistent brake, sign-in log, optional authenticator).
/// The cookie keeps Pennino's name <c>pennino_session</c> (the privacy page names it); scheme and session claim are the library's, so a
/// browser signed in before the switch signs in once more. The authenticator secret gets its own Data Protection purpose (no secret of
/// this kind existed before). In the local mode the sign-in stays password-only until the owner sets up an authenticator, and no setup
/// code is asked for. Creating an MCP token needs a fresh sign-in (the library default): the settings page opens a step-up panel when the
/// API asks for it.
/// </summary>
public static class PenninoAuthSettings
{
    public const string SecretPurpose = "Klacks.Pennino.Auth.v1";
    public const string TotpIssuer = "Pennino";

    /// <param name="auth">The Auth options of Klacks.Common, inside the AddKlacksCommon callback</param>
    public static void Apply(KcAuthOptions auth)
    {
        auth.Enabled = true;
        auth.SecretPurpose = SecretPurpose;
        auth.TotpIssuer = TotpIssuer;
        auth.CookieName = SessionCookie.Name;
        auth.FreshSignInForMcpTokens = true;
    }
}
