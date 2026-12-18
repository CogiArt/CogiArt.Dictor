// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Auth;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Security;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Pennino's settings of the Auth area. Since package P3 of the server-mode plan the settings page has a step-up panel, so creating an
/// MCP token needs a fresh sign-in again (the temporary exception of P1 is gone; McpTokenFreshSignInApiTests proves the flow).
/// </summary>
[TestFixture]
public class PenninoAuthSettingsTests
{
    [Test]
    public void The_auth_area_is_on_with_pennino_names_and_a_token_creation_needs_a_fresh_sign_in()
    {
        var auth = new KcAuthOptions();

        PenninoAuthSettings.Apply(auth);

        auth.Enabled.ShouldBeTrue();
        auth.CookieName.ShouldBe(SessionCookie.Name);
        auth.SecretPurpose.ShouldBe(PenninoAuthSettings.SecretPurpose);
        auth.TotpIssuer.ShouldBe(PenninoAuthSettings.TotpIssuer);
        auth.RequireSetupCode.ShouldBeFalse();
        auth.FreshSignInForMcpTokens.ShouldBeTrue();
    }
}
