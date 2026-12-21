// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Llm.Speech;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Tests.Integration;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The secrets folder Atrium writes for an installed Dictor (spec §8.6, "Secrets out": one file per setting) is read without a code
/// change: <c>ConnectionStrings__Default</c> (own role on Atrium's PostgreSQL, database <c>dictor</c>), <c>Speech__LocalSttUrl</c> and
/// <c>Speech__ApiKey</c> (Atrium's Stt and Dictor's client key), and the data root. A file wins over appsettings and the environment, a
/// trailing line break is removed, a missing folder stops the start, and no folder leaves the configuration unchanged. A file Dictor does not use
/// (Atrium also writes <c>Atrium__BackupKey</c> there) neither stops the start nor reaches the log.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SecretFilesConfigurationTests
{
    private const string AtriumConnectionString = "Host=127.0.0.1;Port=5580;Database=dictor;Username=dictor;Password=from-atrium";
    private const string AtriumSttUrl = "http://127.0.0.1:5575/";
    private const string ClientKey = "client-key-of-dictor";
    private const string DataRoot = @"C:\ProgramData\CogiArtDictor\data";
    private const string BackupKeyFile = "Atrium__BackupKey";
    private const string BackupKeyValue = "atrium-backup-key-sentinel-6f1e9c";
    private const string DevelopmentConnectionString = "Host=localhost;Port=5434;Database=dictor;Username=postgres;Password=admin";

    private string _folder = null!;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"dictor-secrets-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_folder, recursive: true);

    [Test]
    public void Atrium_written_files_supply_the_connection_string_the_speech_service_and_the_data_root()
    {
        Write("ConnectionStrings__Default", AtriumConnectionString + "\r\n");
        Write("Speech__LocalSttUrl", AtriumSttUrl + "\n");
        Write("Speech__ApiKey", ClientKey);
        Write("Dictor__DataRoot", DataRoot);

        var configuration = Build(_folder);

        var connectionString = configuration.GetConnectionString(DictorDatabaseSetup.ConnectionStringName);
        connectionString.ShouldBe(AtriumConnectionString);
        DictorDatabaseName.Require(connectionString).ShouldBe(AtriumConnectionString);
        configuration[DictorSpeechSettings.LocalSttUrlKey].ShouldBe(AtriumSttUrl);
        configuration["Speech:ApiKey"].ShouldBe(ClientKey);
        configuration[DictorDataRoot.Key].ShouldBe(DataRoot);
    }

    [Test]
    public void Without_a_folder_the_configuration_is_unchanged()
    {
        Build(null).GetConnectionString(DictorDatabaseSetup.ConnectionStringName).ShouldBe(DevelopmentConnectionString);
        Build("  ").GetConnectionString(DictorDatabaseSetup.ConnectionStringName).ShouldBe(DevelopmentConnectionString);
    }

    [Test]
    public void A_named_folder_that_does_not_exist_stops_the_start()
    {
        var missing = Path.Combine(_folder, "missing");

        var exception = Should.Throw<InvalidOperationException>(() => Build(missing));

        exception.Message.ShouldContain(SecretFilesConfiguration.DirectoryVariable);
        exception.Message.ShouldNotContain(missing);
    }

    [Test]
    public void Whitespace_inside_or_before_a_value_is_kept()
    {
        Write("Speech__ApiKey", " key with spaces \n");

        Build(_folder)["Speech:ApiKey"].ShouldBe(" key with spaces ");
    }

    [Test]
    public void An_unknown_file_such_as_atriums_backup_key_is_loaded_without_touching_dictor_settings()
    {
        Write(BackupKeyFile, BackupKeyValue + "\n");

        var configuration = Build(_folder);

        configuration["Atrium:BackupKey"].ShouldBe(BackupKeyValue);
        configuration.GetConnectionString(DictorDatabaseSetup.ConnectionStringName).ShouldBe(DevelopmentConnectionString);
    }

    [Test]
    public async Task Dictor_starts_with_atriums_backup_key_in_the_folder_and_never_logs_its_value()
    {
        await TestDatabase.ResetAsync();
        Write(BackupKeyFile, BackupKeyValue + "\n");
        var log = new TextCapturingLogger();
        var previous = Environment.GetEnvironmentVariable(SecretFilesConfiguration.DirectoryVariable);
        Environment.SetEnvironmentVariable(SecretFilesConfiguration.DirectoryVariable, _folder);
        try
        {
            using var factory = new DictorApiFactory(services: services =>
            {
                services.AddSingleton<ILoggerProvider>(log);
                services.AddLogging(logging => logging.AddFilter<TextCapturingLogger>(null, LogLevel.Trace));
            });
            using var client = factory.CreateClient();

            var health = await client.GetAsync(HealthEndpoint.Path);
            using var signedIn = await factory.CreateSignedInClientAsync();

            health.StatusCode.ShouldBe(HttpStatusCode.OK);
            log.Entries.ShouldNotBeEmpty();
            log.Entries.ShouldAllBe(entry => !entry.Contains(BackupKeyValue));
        }
        finally
        {
            Environment.SetEnvironmentVariable(SecretFilesConfiguration.DirectoryVariable, previous);
            await TestDatabase.RemoveOwnerAsync();
        }
    }

    private void Write(string name, string value) => File.WriteAllText(Path.Combine(_folder, name), value);

    private static IConfiguration Build(string? folder) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = DevelopmentConnectionString })
            .AddDictorSecretFiles(folder)
            .Build();
}
