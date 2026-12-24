// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Security;
using CogiArt.Dictor.Tests.Architecture;
using Microsoft.Extensions.Configuration;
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

        DictorAuthSettings.Apply(auth, Settings(null));

        auth.Enabled.ShouldBeTrue();
        auth.CookieName.ShouldBe(SessionCookie.Name);
        auth.SecretPurpose.ShouldBe(DictorAuthSettings.SecretPurpose);
        auth.TotpIssuer.ShouldBe(DictorAuthSettings.TotpIssuer);
        auth.RequireSetupCode.ShouldBeFalse();
        auth.SignInAtHouse.ShouldBeFalse();
        auth.FreshSignInForMcpTokens.ShouldBeTrue();
    }

    [TestCase("true", true)]
    [TestCase("false", false)]
    public void One_setting_hands_the_sign_in_to_the_house(string value, bool expected)
    {
        var auth = new KcAuthOptions();

        DictorAuthSettings.Apply(auth, Settings(value));

        auth.SignInAtHouse.ShouldBe(expected);
    }

    [Test]
    public void A_value_that_is_neither_does_not_start_an_open_app() =>
        Should.Throw<InvalidOperationException>(() => DictorAuthSettings.Apply(new KcAuthOptions(), Settings("yes")));

    [Test]
    public void The_server_scripts_know_the_setting_by_its_name()
    {
        var conf = File.ReadAllLines(Path.Combine(RepositoryPaths.RepositoryRoot(), "deploy", "app.conf"));

        conf.ShouldContain(
            "HOUSE_SIGN_IN_SETTING=" + DictorAuthSettings.SignInAtHouseKey.Replace(ConfigurationPath.KeyDelimiter, "__", StringComparison.Ordinal));
    }

    private static IConfiguration Settings(string? signInAtHouse) =>
        new ConfigurationBuilder().AddInMemoryCollection([KeyValuePair.Create(DictorAuthSettings.SignInAtHouseKey, signInAtHouse)]).Build();
}
