// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Tests.Integration;

/// <summary>
/// The database of the integration tests (<c>pennino_test</c> only; the guard refuses any other name). The first use creates it when
/// missing and migrates it once per run; a reset empties the tables.
/// </summary>
internal static class TestDatabase
{
    private const string ConnectionVariable = "PENNINO_TEST_DB";
    private const string LocalDefault =
        "Host=localhost;Port=5434;Database=pennino_test;Username=postgres;Password=admin";

    private static bool _migrated;

    internal static string ConnectionString =>
        TestDatabaseGuard.Require(Environment.GetEnvironmentVariable(ConnectionVariable) ?? LocalDefault);

    internal static DbContextOptionsBuilder<PenninoDbContext> CreateOptionsBuilder() =>
        Configure(new DbContextOptionsBuilder<PenninoDbContext>());

    internal static TBuilder Configure<TBuilder>(TBuilder builder) where TBuilder : DbContextOptionsBuilder
    {
        builder.UseNpgsql(ConnectionString).UseSnakeCaseNamingConvention();
        return builder;
    }

    internal static PenninoDbContext CreateContext() => new(CreateOptionsBuilder().Options);

    internal static async Task ResetAsync()
    {
        await using var context = CreateContext();
        await EnsureMigratedAsync(context);
        await context.Database.ExecuteSqlRawAsync("TRUNCATE mcp_access_token, speech_glossary_entry, speech_setting, owner_preference, owner_profile, llm_task_model, llm_model_sync_log, llm_model_setting, llm_provider_setting, filing, draft_file, draft, order_message, writing_order, owner_recovery_code, sign_in_event, auth_throttle, owner_session, owner_account CASCADE");
    }

    /// <summary>Removes the owner and, by cascade, every session and recovery code, and the brake counters, so the next test starts at the first-start setup with no lock.</summary>
    internal static async Task RemoveOwnerAsync()
    {
        await using var context = CreateContext();
        await EnsureMigratedAsync(context);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM owner_account; DELETE FROM auth_throttle");
    }

    private static async Task EnsureMigratedAsync(PenninoDbContext context)
    {
        if (!_migrated)
        {
            await context.Database.MigrateAsync();
            _migrated = true;
        }
    }
}
