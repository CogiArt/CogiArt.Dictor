// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using CogiArt.Common.Api.Llm.Secrets;
using CogiArt.Common.Api.Llm.Settings;
using CogiArt.Dictor.Tests.Architecture;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The migration <c>AppLink</c> only adds the column <c>llm_provider_setting.is_shared</c> (false for every existing row) and the table
/// <c>app_link_source</c>: stored providers, keys, models and task choices stay unchanged, and a key stored before it still opens. Its
/// code also adds <c>xmin</c>, the row version of a provider; that is PostgreSQL's own system column, so the SQL never names it.
/// </summary>
[TestFixture]
public partial class AppLinkMigrationTests
{
    private const string MigrationFiles = "*_AppLink.cs";
    private const string MigrationBefore = "20261218211743_LibraryAuth";
    private const string UpStart = "protected override void Up(";
    private const string DownStart = "protected override void Down(";
    private const string Key = "sk-key-stored-before-the-app-link-3307";
    private const string DeepSeek = "deepseek";
    private const string ModelId = "deepseek-chat-test";
    private const string SelectRows =
        "SELECT (to_jsonb(p) - 'is_shared')::text AS \"Value\" FROM llm_provider_setting p " +
        "UNION ALL SELECT to_jsonb(m)::text FROM llm_model_setting m " +
        "UNION ALL SELECT to_jsonb(t)::text FROM llm_task_model t ORDER BY 1";
    private const string CountShared = "SELECT count(*)::int AS \"Value\" FROM llm_provider_setting WHERE is_shared";

    [Test]
    public void The_migration_only_adds_the_column_and_the_table()
    {
        var file = Directory.GetFiles(
            Path.Combine(RepositoryPaths.ApiRoot(), "Infrastructure", "Persistence", "Migrations"), MigrationFiles).Single();
        var source = File.ReadAllText(file);
        var up = source[source.IndexOf(UpStart, StringComparison.Ordinal)..source.IndexOf(DownStart, StringComparison.Ordinal)];

        MigrationCall().Matches(up).Select(match => match.Groups[1].Value).ShouldBe(["AddColumn", "AddColumn", "CreateTable"], ignoreOrder: true);
        AddedName().Matches(up).Select(match => match.Groups[1].Value).ShouldBe(["is_shared", "xmin", "app_link_source"], ignoreOrder: true);
    }

    [Test]
    public void The_sql_of_the_migration_adds_no_xmin_column()
    {
        using var context = TestDatabase.CreateContext();

        var sql = context.GetService<IMigrator>().GenerateScript(MigrationBefore);

        sql.ShouldContain("ADD is_shared");
        sql.ShouldContain("CREATE TABLE app_link_source");
        sql.ShouldNotContain("xmin");
    }

    [Test]
    public async Task Existing_providers_keys_models_and_task_choices_survive_the_migration()
    {
        await TestDatabase.ResetAsync();
        using var factory = new DictorApiFactory();
        using var client = await factory.CreateSignedInClientAsync();
        await client.PutAsJsonAsync($"/api/llm/providers/{DeepSeek}", new { apiKey = Key, isEnabled = true });
        await client.PostAsJsonAsync("/api/llm/models", new { modelId = ModelId, modelName = "Chat", apiModelId = "deepseek-chat", providerId = DeepSeek });
        (await client.PutAsJsonAsync("/api/llm/tasks/writing", new { modelId = ModelId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var context = TestDatabase.CreateContext();
        var migrator = context.GetService<IMigrator>();
        List<string> before;
        await migrator.MigrateAsync(MigrationBefore);
        try
        {
            before = await context.Database.SqlQueryRaw<string>(SelectRows).ToListAsync();
        }
        finally
        {
            await migrator.MigrateAsync();
        }

        (await context.Database.SqlQueryRaw<string>(SelectRows).ToListAsync()).ShouldBe(before);
        (await context.Database.SqlQueryRaw<int>(CountShared).ToListAsync()).Single().ShouldBe(0);
        (await context.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
        var stored = await context.Set<LlmProviderSetting>().AsNoTracking().SingleAsync(provider => provider.ProviderId == DeepSeek);
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ISecretProtector>().Unprotect(stored.ProtectedApiKey!).ShouldBe(Key);
    }

    [GeneratedRegex(@"migrationBuilder\.(\w+)")]
    private static partial Regex MigrationCall();

    [GeneratedRegex(@"migrationBuilder\.\w+(?:<\w+>)?\(\s*name: ""(\w+)""")]
    private static partial Regex AddedName();
}
