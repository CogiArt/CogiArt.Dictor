// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Hosting;
using CogiArt.Common.Api.Speech.Install;
using CogiArt.Common.Api.Speech.Settings;
using CogiArt.Common.Api.Speech.Status;
using CogiArt.Common.Api.Speech.Stt;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Api.Presentation.Security;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Speech;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Dictor on the composed host of CogiArt.Common in Local mode, bound to <c>127.0.0.1:5090</c> as installed: the library's host filter
/// lets <c>localhost</c> and <c>127.0.0.1</c> through and refuses other names with 400, <c>localhost</c> is still forwarded to the one
/// local address, a write of the signed-in page (Origin <c>http://127.0.0.1:5090</c>, the address the Tauri bar window also loads)
/// passes the library's Origin rule, a foreign origin and a Tauri origin are 403 (no Tauri window writes to the API, so the Tauri origins
/// stay closed), every answer carries exactly one permissions policy that lets the own origin use the microphone, and without an
/// installation key the speech models of the keyless local speech service are still installed.
/// </summary>
[TestFixture]
public class LocalHostingTests
{
    private const string LocalAddress = "http://127.0.0.1:5090";
    private const string LocalhostAddress = "http://localhost:5090";
    private const string SessionPath = "/api/session";
    private const string ThemePath = "/api/preferences/theme";
    private const string ForeignOrigin = "http://evil.example";
    private const string TauriOrigin = "tauri://localhost";
    private const string MicrophoneForOwnOrigin = "microphone=(self)";

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void Dictor_runs_in_local_mode_with_the_session_cookie_under_the_origin_rule()
    {
        var hosting = Start().Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.Hosting;

        hosting.Mode.ShouldBe(KcHostingMode.Local);
        hosting.OriginRuleCookieNames.ShouldBe([SessionCookie.Name]);
        hosting.AllowTauriOrigins.ShouldBeFalse();
    }

    [Test]
    public async Task Localhost_is_forwarded_to_the_one_local_address_and_other_host_names_are_400()
    {
        using var viaLocalhost = Start().CreateGuardedClient(allowAutoRedirect: false, baseAddress: new Uri(LocalhostAddress));
        using var foreign = _factory!.CreateGuardedClient(allowAutoRedirect: false, baseAddress: new Uri("http://evil.example"));

        var forwarded = await viaLocalhost.GetAsync(SessionPath);

        forwarded.StatusCode.ShouldBe(HttpStatusCode.PermanentRedirect);
        forwarded.Headers.Location!.ToString().ShouldBe(LocalAddress + SessionPath);
        (await foreign.GetAsync(SessionPath)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_write_of_the_own_page_passes_and_foreign_or_tauri_origins_are_403()
    {
        using var page = await Start().CreateSignedInClientAsync(new Uri(LocalAddress));

        (await page.PutAsJsonAsync(ThemePath, new { theme = "warm" })).IsSuccessStatusCode.ShouldBeTrue();
        (await WriteWithOriginAsync(page, ForeignOrigin)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await WriteWithOriginAsync(page, TauriOrigin)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task A_write_from_the_localhost_name_of_the_same_port_passes()
    {
        using var page = await Start().CreateSignedInClientAsync(new Uri(LocalAddress));

        (await WriteWithOriginAsync(page, LocalhostAddress)).IsSuccessStatusCode.ShouldBeTrue();
    }

    [Test]
    public async Task Every_answer_carries_one_permissions_policy_with_the_microphone_for_the_own_origin()
    {
        using var page = Start().CreateGuardedClient(baseAddress: new Uri(LocalAddress));

        var response = await page.GetAsync(SessionPath);
        var policies = response.Headers.GetValues(SecurityHeaderValues.PermissionsPolicyHeaderName).ToList();

        policies.Count.ShouldBe(1);
        policies[0].ShouldContain(MicrophoneForOwnOrigin);
    }

    [Test]
    public async Task Without_an_installation_key_the_speech_models_are_installed_keyless()
    {
        var stt = new StubLocalSttClient("text");
        var factory = Start(services =>
        {
            services.RemoveAll<ILocalSttClient>();
            services.RemoveAll<ILocalSpeechModelsClient>();
            services.AddSingleton<ILocalSttClient>(stt);
            services.AddSingleton<ILocalSpeechModelsClient>(stt);
        });
        using var page = await factory.CreateSignedInClientAsync(new Uri(LocalAddress));
        await using var scope = factory.Services.CreateAsyncScope();
        var installer = scope.ServiceProvider.GetRequiredService<SpeechModelInstaller>();

        var withoutYes = await installer.RunOnceAsync(CancellationToken.None);

        withoutYes.ShouldBe(SpeechModelInstallState.NotInstalled);
        stt.Installs.ShouldBeEmpty();
        scope.ServiceProvider.GetRequiredService<SpeechModelInstallStatus>().Request([SpeechModelIds.Voice]);

        var state = await installer.RunOnceAsync(CancellationToken.None);

        factory.Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.Speech.HasInstallKey.ShouldBeFalse();
        state.ShouldBe(SpeechModelInstallState.Ready);
        stt.Installs.ShouldBe([SpeechModelIds.Voice]);
    }

    private DictorApiFactory Start(Action<IServiceCollection>? services = null)
    {
        _factory = new DictorApiFactory(settings: new Dictionary<string, string?> { [LocalBindingCheck.UrlsKey] = LocalAddress }, services: services);
        return _factory;
    }

    private static Task<HttpResponseMessage> WriteWithOriginAsync(HttpClient page, string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, ThemePath) { Content = JsonContent.Create(new { theme = "warm" }) };
        request.Headers.Remove(HeaderNames.Origin);
        request.Headers.TryAddWithoutValidation(HeaderNames.Origin, origin);
        page.DefaultRequestHeaders.Remove(HeaderNames.Origin);
        return page.SendAsync(request);
    }
}
