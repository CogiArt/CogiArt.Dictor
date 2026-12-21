// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// Dictor's settings of the hosting area of CogiArt.Common: the local mode (the API listens on this computer only; the library's host
/// filter and Origin rule stay on), the session cookie as the only cookie the Origin rule counts as a sign-in (a stray cookie of a cookie
/// jar does not stop a tool without one). The permissions policy is left to the library's automatic choice (with the speech area on it
/// allows the microphone for the own page); Dictor's own security headers send the same value, and the app's header always wins, so an
/// answer carries exactly one. No extra origins: the shell's window loads the UI from the API's own
/// address, its small circle window talks to the shell only (IPC), so no Tauri origin ever writes to the API.
/// </summary>
public static class DictorHostingSettings
{
    /// <param name="hosting">The hosting options of CogiArt.Common, inside the AddCogiArtCommon callback</param>
    public static void Apply(KcHostingOptions hosting)
    {
        hosting.Mode = KcHostingMode.Local;
        hosting.OriginRuleCookieNames = [SessionCookie.Name];
    }
}
