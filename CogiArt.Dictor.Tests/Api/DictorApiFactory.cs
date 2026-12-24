// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Llm.Speech;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Infrastructure.Preview;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Starts the real application in memory against the test database, with a temporary key ring and a binding URL on a dynamic
/// loopback port (so the canonical-host redirect stays off for the test host name <c>localhost</c>), and a temporary file store
/// folder, a data folder (with the instance secret), an upload buffer folder and a preview work folder that are deleted with the factory (unless the settings name others). The
/// local speech address points to a closed loopback port (unless the settings name another), so no test host ever reaches the owner's
/// running Klacks.Stt on the address of <c>appsettings.json</c>. A guarded client sends the request header and the page's own
/// <c>Origin</c>, as the browser does on every write.
/// </summary>
/// <param name="uiRootPath">Optional folder with a built UI; without it the UI root is a folder that does not exist</param>
/// <param name="settings">Further configuration values, applied after the defaults</param>
/// <param name="services">Optional replacements of registered services, applied last</param>
internal sealed class DictorApiFactory(
    string? uiRootPath = null,
    IReadOnlyDictionary<string, string?>? settings = null,
    Action<IServiceCollection>? services = null)
    : WebApplicationFactory<Program>
{
    internal const string TestOwnerPassword = "integration-owner-password-7e3d";

    private const string LoopbackAnyPortUrl = "http://127.0.0.1:0";
    private const string UnusedLocalSttUrl = "http://127.0.0.1:9/";
    private const string PreviewWorkPathKey = PreviewSettings.SectionName + ":" + nameof(PreviewSettings.WorkPath);
    private const string ConnectionStringKey = "ConnectionStrings:" + DictorDatabaseSetup.ConnectionStringName;
    private const string SessionPath = "/api/session";
    private const string SetupPath = "/api/session/setup";
    private const string LoginPath = "/api/session/login";
    private const string StateProperty = "state";
    private const string SignedInState = "SignedIn";
    private const string SetupRequiredState = "SetupRequired";

    private readonly string _keyRingPath = Path.Combine(Path.GetTempPath(), $"dictor-api-tests-{Guid.NewGuid():N}");
    private readonly string _filesRoot = Path.Combine(Path.GetTempPath(), $"dictor-api-files-{Guid.NewGuid():N}");
    private readonly string _uploadTemp = Path.Combine(Path.GetTempPath(), $"dictor-api-upload-{Guid.NewGuid():N}");
    private readonly string _previewWork = Path.Combine(Path.GetTempPath(), $"dictor-api-preview-{Guid.NewGuid():N}");
    // Never the default: the app writes its instance secret below the data root, over the one of the owner's running Dictor.
    private readonly string _dataRoot = Path.Combine(Path.GetTempPath(), $"dictor-api-data-{Guid.NewGuid():N}");

    internal string FilesRoot => _filesRoot;

    internal string InstanceSecretPath => Path.Combine(_dataRoot, DictorDataRoot.InstanceSecretFile);

    internal string KeyRingPath => _keyRingPath;

    /// <param name="allowAutoRedirect">False to see redirects</param>
    /// <param name="baseAddress">The page's address; null for the factory's default <c>http://localhost</c></param>
    internal HttpClient CreateGuardedClient(bool allowAutoRedirect = true, Uri? baseAddress = null)
    {
        var options = new WebApplicationFactoryClientOptions { AllowAutoRedirect = allowAutoRedirect };
        if (baseAddress is not null)
        {
            options.BaseAddress = baseAddress;
        }

        var client = CreateClient(options);
        client.DefaultRequestHeaders.Add(RequestGuardHeaders.RequiredHeaderName, RequestGuardHeaders.RequiredHeaderValue);
        client.DefaultRequestHeaders.Add(HeaderNames.Origin, client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        return client;
    }

    /// <param name="baseAddress">The page's address; null for the factory's default <c>http://localhost</c></param>
    internal async Task<HttpClient> CreateSignedInClientAsync(Uri? baseAddress = null)
    {
        var client = CreateGuardedClient(baseAddress: baseAddress);
        var state = JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement.GetProperty(StateProperty).GetString();
        if (state == SignedInState)
        {
            return client;
        }

        var path = state == SetupRequiredState ? SetupPath : LoginPath;
        var response = await client.PostAsJsonAsync(path, new { password = TestOwnerPassword });
        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException(
                $"Test sign-in answered {(int)response.StatusCode}. A test left an owner with another password; it must remove the owner.");
        }

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(ConnectionStringKey, TestDatabase.ConnectionString);
        builder.UseSetting(DictorDataRoot.Key, _dataRoot);
        builder.UseSetting(LocalBindingCheck.UrlsKey, LoopbackAnyPortUrl);
        builder.UseSetting(DataProtectionSetup.KeyRingPathKey, _keyRingPath);
        builder.UseSetting(UiHosting.RootPathKey, uiRootPath ?? Path.Combine(Path.GetTempPath(), $"dictor-no-ui-{Guid.NewGuid():N}"));
        builder.UseSetting(FileStoreSettings.RootKey, _filesRoot);
        builder.UseSetting(UploadTempSetup.PathKey, _uploadTemp);
        builder.UseSetting(PreviewWorkPathKey, _previewWork);
        builder.UseSetting(DictorSpeechSettings.LocalSttUrlKey, UnusedLocalSttUrl);
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(collection =>
        {
            collection.RemoveAll<DbContextOptions<DictorDbContext>>();
            collection.RemoveAll<IDbContextOptionsConfiguration<DictorDbContext>>();
            collection.AddDbContext<DictorDbContext>(options => TestDatabase.Configure(options));
            services?.Invoke(collection);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        foreach (var folder in new[] { _keyRingPath, _filesRoot, _uploadTemp, _previewWork, _dataRoot }.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
