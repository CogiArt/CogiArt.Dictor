// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Security;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Dictor's settings of the Auth area. Since package P3 of the server-mode plan the settings page has a step-up panel, so creating an
/// MCP token needs a fresh sign-in again (the temporary exception of P1 is gone; McpTokenFreshSignInApiTests proves the flow).
/// </summary>
[TestFixture]
public class DictorAuthSettingsTests
{
    [Test]
    public void The_auth_area_is_on_with_dictor_names_and_a_token_creation_needs_a_fresh_sign_in()
    {
        var auth = new KcAuthOptions();

        DictorAuthSettings.Apply(auth);

        auth.Enabled.ShouldBeTrue();
        auth.CookieName.ShouldBe(SessionCookie.Name);
        auth.SecretPurpose.ShouldBe(DictorAuthSettings.SecretPurpose);
        auth.TotpIssuer.ShouldBe(DictorAuthSettings.TotpIssuer);
        auth.RequireSetupCode.ShouldBeFalse();
        auth.FreshSignInForMcpTokens.ShouldBeTrue();
    }
}
