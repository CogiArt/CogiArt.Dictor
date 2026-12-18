// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Auth;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Security;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Pennino's settings of the Auth area. The MCP token route needs no fresh sign-in only until the UI has a step-up form (package P3 of
/// the server-mode plan); this test keeps that exception visible, so it is switched back on deliberately and not forgotten.
/// </summary>
[TestFixture]
public class PenninoAuthSettingsTests
{
    [Test]
    public void The_auth_area_is_on_with_pennino_names_and_the_mcp_freshness_exception_until_the_step_up_form_exists()
    {
        var auth = new KcAuthOptions();

        PenninoAuthSettings.Apply(auth);

        auth.Enabled.ShouldBeTrue();
        auth.CookieName.ShouldBe(SessionCookie.Name);
        auth.SecretPurpose.ShouldBe(PenninoAuthSettings.SecretPurpose);
        auth.TotpIssuer.ShouldBe(PenninoAuthSettings.TotpIssuer);
        auth.RequireSetupCode.ShouldBeFalse();
        auth.FreshSignInForMcpTokens.ShouldBeFalse("switch it on together with the step-up form of the token card (P3)");
    }
}
