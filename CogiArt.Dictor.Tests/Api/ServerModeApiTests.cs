// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using CogiArt.Common.Api.Auth.Maintenance;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Core.Outbound;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Common.Api.Mcp;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Common.Api.Speech.Settings;
using CogiArt.Common.Api.Speech.Stt;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Llm.Speech;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Infrastructure.Time;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Api.Presentation.Mcp;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Scripts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The server mode switched on by configuration: the public origin is the only host, HSTS is sent, the first set-up asks for the code
/// from a file, nothing local (the instance secret) is written, and the outbound address guard does not cover the local speech service;
/// an unknown mode stops the start.
/// </summary>
[TestFixture]
public class ServerModeApiTests
{
    private const string PublicOrigin = "https://dictor.example.org";
    private const string Password = "test-certificate-password-91ad";
    private const string SessionPath = "/api/session";
    private const int RsaKeyBits = 2048;
    private const string HealthPath = "/health";
    private const string McpPath = "/mcp";
    private const string WindowsSocketUrl = "http://unix:/run/dictor/api.sock";
    private const string SocketFolderName = "run";
    private const string SocketFileName = "api.sock";
    private const string AllowedEndpointKey = "Dictor:Hosting:AllowedPrivateEndpoints:0";
    private const string ListedSpeechModel = "listed-model";

    // The test server has no socket, so the start check needs a proxy network next to the factory's TCP binding.
    private const string ProxyNetwork = "10.20.0.0/24";

    private string _folder = null!;
    private DictorApiFactory? _factory;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _folder = Path.Combine(Path.GetTempPath(), $"dictor-server-mode-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown()
    {
        _factory?.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Test]
    public async Task The_session_answers_on_the_public_origin_as_a_server_with_hsts()
    {
        using var client = StartServer();

        var response = await client.GetAsync(SessionPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var state = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        state.GetProperty("serverMode").GetBoolean().ShouldBeTrue();
        state.GetProperty("setupCodeRequired").GetBoolean().ShouldBeTrue();
        response.Headers.Contains("Strict-Transport-Security").ShouldBeTrue();
        response.Headers.GetValues("Content-Security-Policy").ShouldHaveSingleItem();
        File.Exists(_factory!.InstanceSecretPath).ShouldBeFalse();
    }

    [Test]
    public async Task Another_host_is_refused()
    {
        using var client = StartServer();
        using var request = new HttpRequestMessage(HttpMethod.Get, SessionPath);
        request.Headers.Host = "localhost";

        (await client.SendAsync(request)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [TestCase("/api/instance/busy")]
    [TestCase("/api/instance/ping?nonce=0000000000000000000000000000000000000000000000000000000000000000")]
    public async Task The_instance_endpoints_of_the_desktop_client_are_gone_even_for_a_local_caller(string path)
    {
        using var client = StartServer();

        (await client.GetAsync(path)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public void A_server_guards_outgoing_addresses_and_opens_only_the_configured_ones()
    {
        using var client = StartServer(new Dictionary<string, string?> { [AllowedEndpointKey] = "127.0.0.1:11434" });

        var guard = _factory!.Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.OutboundAddressGuard;

        guard.Enabled.ShouldBe(true);
        guard.AllowedPrivateEndpoints.ShouldHaveSingleItem().ShouldBe("127.0.0.1:11434");
    }

    [Test]
    public async Task A_server_reaches_the_local_speech_service_on_loopback_without_an_allow_list_entry()
    {
        using var speech = new FakeSpeechService(ListedSpeechModel);
        using var client = StartServer(new Dictionary<string, string?> { [DictorSpeechSettings.LocalSttUrlKey] = speech.Url });
        await using var scope = _factory!.Services.CreateAsyncScope();
        var target = scope.ServiceProvider.GetRequiredService<LocalSpeechTarget>();
        using var guarded = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(LlmHttpClientNames.CloudStt);

        var refused = await Should.ThrowAsync<HttpRequestException>(() => guarded.GetAsync(target.Address));
        var listed = await scope.ServiceProvider.GetRequiredService<ILocalSpeechModelsClient>()
            .ListInstalledAsync(target.Address, CancellationToken.None);

        KcOutboundAddressRefusedException.IsIn(refused).ShouldBeTrue();
        target.Address.ShouldBe(speech.Url);
        listed.ShouldNotBeNull().ShouldBe([ListedSpeechModel]);
    }

    [TestCase("127.0.0.1")]
    [TestCase("ollama.example")]
    [TestCase("192.168.1.0/24")]
    [TestCase("169.254.169.254:80")]
    [TestCase("[fe80::1]:80")]
    [TestCase("[::ffff:169.254.169.254]:80")]
    [TestCase("not an entry:x")]
    public void An_unsafe_entry_of_the_allow_list_stops_the_start(string entry) =>
        Should.Throw<Exception>(() => StartServer(new Dictionary<string, string?> { [AllowedEndpointKey] = entry }))
            .ToString().ShouldContain(DictorOutboundGuard.EntryProblem);

    [Test]
    public void A_local_install_keeps_the_guard_off()
    {
        _factory = new DictorApiFactory();

        _factory.Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.OutboundAddressGuard.IsOn.ShouldBeFalse();
    }

    [Test]
    public async Task Forwarded_headers_the_proxy_setting_did_not_take_show_in_the_health_answer()
    {
        using var client = StartServer();
        (await client.GetStringAsync(HealthPath)).ShouldBe("Healthy");

        using var request = new HttpRequestMessage(HttpMethod.Get, SessionPath);
        request.Headers.Add("X-Forwarded-For", "203.0.113.5");
        await client.SendAsync(request);

        (await client.GetStringAsync(HealthPath)).ShouldBe("Degraded");
    }

    [TestCase(true, "127.0.0.1", HttpStatusCode.Unauthorized)]
    [TestCase(true, "::1", HttpStatusCode.Unauthorized)]
    [TestCase(true, "203.0.113.5", HttpStatusCode.NotFound)]
    [TestCase(true, null, HttpStatusCode.NotFound)]
    [TestCase(false, "127.0.0.1", HttpStatusCode.NotFound)]
    public async Task Mcp_on_a_server_answers_only_this_server_and_only_when_allowed(bool allowed, string? client, HttpStatusCode expected)
    {
        using var server = StartServer(
            allowed ? new Dictionary<string, string?> { [DictorMcpSetup.SameMachineKey] = "true" } : null, overSocket: true);
        using var request = new HttpRequestMessage(HttpMethod.Post, McpPath)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        if (client is not null)
        {
            request.Headers.Add("X-Forwarded-For", client);
        }

        (await server.SendAsync(request)).StatusCode.ShouldBe(expected);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Ratio_is_the_only_app_the_setup_knows_and_gets_only_the_orders_of_its_token(bool allowed)
    {
        using var client = StartServer(allowed ? new Dictionary<string, string?> { [DictorMcpSetup.SameMachineKey] = "true" } : null);
        await client.GetAsync(SessionPath);

        _factory!.Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.Mcp.AppPartners
            .ShouldHaveSingleItem().ShouldBe(new KcMcpAppPartner("ratio", "Ratio", McpScopes.OwnOrders));
        (await RunAppTokenCommandAsync("status", "ratio")).ShouldBe((KcAppTokenCommandLine.SucceededExitCode, "state=none"));
        (await RunAppTokenCommandAsync("status", "auditus")).ExitCode.ShouldBe(KcAppTokenCommandLine.UsageExitCode);
    }

    [Test]
    public async Task A_no_to_ratio_is_kept_while_the_route_is_closed()
    {
        using var client = StartServer();
        await client.GetAsync(SessionPath);

        (await RunAppTokenCommandAsync("deny", "ratio")).ExitCode.ShouldBe(KcAppTokenCommandLine.SucceededExitCode);

        (await RunAppTokenCommandAsync("status", "ratio")).Output.ShouldStartWith("state=revoked ");
    }

    [Test]
    public async Task The_owner_commands_work_on_a_server()
    {
        using var client = StartServer();
        await client.GetAsync(SessionPath);

        var (linkExit, link) = await RunOwnerCommandAsync("--setup-link");
        var (lookExit, look) = await RunOwnerCommandAsync("--reset-owner");
        var (resetExit, _) = await RunOwnerCommandAsync("--reset-owner", "--confirm");

        linkExit.ShouldBe(0);
        link.ShouldStartWith(PublicOrigin + "/");
        lookExit.ShouldBe(0);
        look.ShouldContain("No owner exists");
        resetExit.ShouldBe(0);
        File.Exists(Path.Combine(_folder, "data", "setup-code")).ShouldBeFalse();
    }

    [Test]
    public void The_app_runs_on_the_clock_of_the_configured_time_zone()
    {
        _factory = new DictorApiFactory(settings: new Dictionary<string, string?> { [DictorTimeZone.Key] = "Asia/Tokyo" });

        _factory.Services.GetRequiredService<TimeProvider>().LocalTimeZone.BaseUtcOffset.ShouldBe(TimeSpan.FromHours(9));
    }

    [Test]
    public void An_unknown_hosting_mode_stops_the_start()
    {
        _factory = new DictorApiFactory(settings: new Dictionary<string, string?> { [DictorHostingMode.ModeKey] = "Sever" });

        Should.Throw<InvalidOperationException>(() => _factory.CreateClient()).Message.ShouldBe(DictorHostingMode.UnknownModeProblem);
    }

    private async Task<(int ExitCode, string Output)> RunOwnerCommandAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = await KcOwnerCommandLine.RunAsync(_factory!.Services, args, output, error);
        return (exitCode, output.ToString() + error);
    }

    private async Task<(int ExitCode, string Output)> RunAppTokenCommandAsync(params string[] args)
    {
        using var output = new StringWriter();
        var exitCode = await KcAppTokenCommandLine.RunAsync(_factory!.Services, [KcAppTokenCommandLine.Switch, .. args], output, TextWriter.Null);
        return (exitCode, output.ToString().Trim());
    }

    private HttpClient StartServer(IReadOnlyDictionary<string, string?>? extra = null, bool overSocket = false)
    {
        var certificate = Path.Combine(_folder, "keyring.pfx");
        using (var rsa = RSA.Create(RsaKeyBits))
        {
            var request = new CertificateRequest("CN=Dictor server mode test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
            File.WriteAllBytes(certificate, created.Export(X509ContentType.Pkcs12, Password));
        }

        var settings = new Dictionary<string, string?>
        {
            [WebHostDefaults.EnvironmentKey] = "Production",
            [DictorHostingMode.ModeKey] = "Server",
            [DictorHostingMode.PublicOriginKey] = PublicOrigin,
            [DictorDataRoot.Key] = Path.Combine(_folder, "data"),
            [DataProtectionSetup.CertificatePathKey] = certificate,
            [DataProtectionSetup.CertificatePasswordKey] = Password,
        };
        foreach (var (key, value) in extra ?? new Dictionary<string, string?>())
        {
            settings[key] = value;
        }

        if (overSocket)
        {
            settings["urls"] = OperatingSystem.IsWindows() ? WindowsSocketUrl : "http://unix:" + StandInSocket();
        }

        _factory = new DictorApiFactory(settings: settings, services: services =>
        {
            if (overSocket)
            {
                return;
            }

            services.PostConfigure<CogiArtCommonOptions>(options => options.Hosting.TrustedProxyNetwork = ProxyNetwork);
            services.AddTransient<IStartupFilter, LoopbackCallerFilter>();
        });
        return _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(PublicOrigin) });
    }

    // The test server creates no socket (and on Windows the start check only reads the URL): an empty file stands where Kestrel would, and its connections have no client address.
    private string StandInSocket()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_folder, SocketFolderName)).FullName;
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
        }

        var socket = Path.Combine(folder, SocketFileName);
        File.WriteAllBytes(socket, []);
        return socket;
    }

    private sealed class LoopbackCallerFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                return following(context);
            });
            next(app);
        };
    }
}
