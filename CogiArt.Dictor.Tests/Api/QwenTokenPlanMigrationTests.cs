// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The Qwen Cloud preset moves to its Token Plan address only where it still has the former pay-as-you-go address; an address the user
/// entered stays, the key column stays, and going back changes nothing. Each test leaves the database at the head.
/// </summary>
[TestFixture]
[NonParallelizable]
public class QwenTokenPlanMigrationTests
{
    private const string MigrationBeforeTheMove = "20261218052941_LibraryMcpTokens";
    private const string FormerUrl = "https://ap-southeast-1.maas.qwencloudapi.com/compatible-mode/v1/";
    private const string TokenPlanUrl = "https://token-plan.maas.qwencloudapi.com/compatible-mode/v1/";
    private const string CustomUrl = "https://dashscope-intl.aliyuncs.com/compatible-mode/v1/";
    private const string ProtectedKey = "protected-key-kept";
    private const string InsertQwen =
        "INSERT INTO llm_provider_setting (id, provider_id, provider_name, protected_api_key, base_url, api_version, requires_api_key, is_enabled, priority) " +
        "VALUES (gen_random_uuid(), 'qwen', 'Qwen Cloud', {0}, {1}, 'v1', true, true, 50)";
    private const string SelectUrl = "SELECT base_url AS \"Value\" FROM llm_provider_setting WHERE provider_id = 'qwen'";
    private const string SelectKey = "SELECT protected_api_key AS \"Value\" FROM llm_provider_setting WHERE provider_id = 'qwen'";

    [Test]
    public async Task The_former_preset_address_becomes_the_token_plan_address_and_the_key_stays()
    {
        var (url, key) = await MigrateFromAsync(FormerUrl, migrateBackAgain: false);

        url.ShouldBe(TokenPlanUrl);
        key.ShouldBe(ProtectedKey);
    }

    [Test]
    public async Task An_address_the_user_entered_stays()
    {
        (await MigrateFromAsync(CustomUrl, migrateBackAgain: false)).Url.ShouldBe(CustomUrl);
    }

    [Test]
    public async Task Going_back_changes_nothing()
    {
        (await MigrateFromAsync(FormerUrl, migrateBackAgain: true)).Url.ShouldBe(TokenPlanUrl);
    }

    private static async Task<(string Url, string Key)> MigrateFromAsync(string storedUrl, bool migrateBackAgain)
    {
        await TestDatabase.ResetAsync();
        await using var context = TestDatabase.CreateContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(MigrationBeforeTheMove);
        try
        {
            await context.Database.ExecuteSqlRawAsync(InsertQwen, ProtectedKey, storedUrl);
            await migrator.MigrateAsync();
            if (migrateBackAgain)
            {
                await migrator.MigrateAsync(MigrationBeforeTheMove);
            }

            return ((await context.Database.SqlQueryRaw<string>(SelectUrl).ToListAsync()).Single(),
                (await context.Database.SqlQueryRaw<string>(SelectKey).ToListAsync()).Single());
        }
        finally
        {
            await migrator.MigrateAsync();
            await TestDatabase.ResetAsync();
        }
    }
}
