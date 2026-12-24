// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AppLink;

namespace CogiArt.Dictor.Api.Infrastructure.AppLink;

/// <summary>
/// Dictor's choices for the AppLink area of CogiArt.Common: Dictor is a linked app only (it can pull the AI providers of another app,
/// it hands none out), gives its own name at the source and protects the link's stored secrets under its own Data Protection purpose.
/// Without a link nothing changes and no call goes out. The return origin is where the owner's browser comes back to from the app that
/// signs in for Dictor.
/// </summary>
public static class DictorAppLinkSettings
{
    public const string SecretPurpose = "CogiArt.Dictor.AppLink.v1";
    public const string AppName = "Dictor";

    /// <param name="appLink">The AppLink options of CogiArt.Common, inside the AddCogiArtCommon callback</param>
    /// <param name="returnOrigin">The address a browser opens Dictor under; null in the server mode, where the public origin stands in</param>
    public static void Apply(KcAppLinkOptions appLink, string? returnOrigin)
    {
        appLink.ReturnOrigin = returnOrigin;
        appLink.LinkedEnabled = true;
        appLink.AppName = AppName;
        appLink.SecretPurpose = SecretPurpose;
    }
}
