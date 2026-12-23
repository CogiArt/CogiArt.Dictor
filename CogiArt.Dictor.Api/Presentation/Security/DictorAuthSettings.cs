// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Security;

/// <summary>
/// Dictor's settings of the Auth area of CogiArt.Common (owner sign-in, sessions, persistent brake, sign-in log, optional authenticator).
/// The cookie keeps Dictor's name <c>dictor_session</c> (the privacy page names it); scheme and session claim are the library's, so a
/// browser signed in before the switch signs in once more. The authenticator secret gets its own Data Protection purpose (no secret of
/// this kind existed before). In the local mode the sign-in stays password-only until the owner sets up an authenticator, and no setup
/// code is asked for; in the server mode the library demands the authenticator and the setup code from the given file. Creating an MCP token needs a fresh sign-in (the library default): the settings page opens a step-up panel when the
/// API asks for it.
/// </summary>
public static class DictorAuthSettings
{
    public const string SecretPurpose = "CogiArt.Dictor.Auth.v1";
    public const string TotpIssuer = "Dictor";

    /// <param name="auth">The Auth options of CogiArt.Common, inside the AddCogiArtCommon callback</param>
    /// <param name="setupCodeFile">The file of the one-time setup code in the server mode, else null</param>
    public static void Apply(KcAuthOptions auth, string? setupCodeFile = null)
    {
        auth.Enabled = true;
        auth.SecretPurpose = SecretPurpose;
        auth.TotpIssuer = TotpIssuer;
        auth.CookieName = SessionCookie.Name;
        auth.FreshSignInForMcpTokens = true;
        auth.SetupCodeFile = setupCodeFile;
    }
}
