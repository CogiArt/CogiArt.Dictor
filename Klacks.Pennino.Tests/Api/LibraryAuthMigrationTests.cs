// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Klacks.Common.Api.Auth.Accounts;
using Klacks.Pennino.Tests.Architecture;
using Klacks.Pennino.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The move of the owner sign-in to the Auth area of Klacks.Common keeps the owner: the migration <c>LibraryAuth</c> only adds (no table,
/// column, foreign key, index or check constraint of the existing data is dropped, renamed or retyped in <c>Up</c>), and an owner written
/// in Pennino's former shape (hash of Pennino's own hasher, a session row without the new columns) signs in with the same password after
/// it, with the owner row unchanged.
/// </summary>
[TestFixture]
public partial class LibraryAuthMigrationTests
{
    private const string MigrationFile = "20261218211743_LibraryAuth.cs";
    private const string MigrationBeforeTheMove = "20261218130000_DraftInsertedValues";
    private const string UpStart = "protected override void Up(";
    private const string DownStart = "protected override void Down(";
    private const string OwnerPassword = "former-owner-password-4b2c";
    private const string InsertOldOwner =
        "INSERT INTO owner_account (id, password_hash, created_utc, password_changed_utc) VALUES (1, {0}, {1}, {1})";
    private const string InsertOldSession =
        "INSERT INTO owner_session (id, owner_id, token_hash, created_utc, last_seen_utc, authenticated_utc, idle_expires_utc, " +
        "absolute_expires_utc) VALUES ({0}, 1, {1}, {2}, {2}, {2}, {3}, {4})";
    private const string SelectOwner =
        "SELECT password_hash || '|' || created_utc::text || '|' || password_changed_utc::text AS \"Value\" FROM owner_account";
    private const string SelectSessionMethod = "SELECT auth_method AS \"Value\" FROM owner_session WHERE id = {0}";

    [Test]
    public void The_migration_drops_renames_and_retypes_nothing()
    {
        var source = File.ReadAllText(Path.Combine(
            RepositoryPaths.ApiRoot(), "Infrastructure", "Persistence", "Migrations", MigrationFile));
        var up = source[source.IndexOf(UpStart, StringComparison.Ordinal)..source.IndexOf(DownStart, StringComparison.Ordinal)];

        DestructiveCall().Matches(up).Select(match => match.Value).ShouldBeEmpty();
        up.ShouldContain("AddColumn");
    }

    [Test]
    public async Task An_owner_of_the_former_shape_signs_in_with_the_same_password_after_the_migration()
    {
        await TestDatabase.ResetAsync();
        var hash = new AspNetOwnerPasswordHasher().Hash(OwnerPassword);
        var sessionId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        string ownerBefore;
        await using (var context = TestDatabase.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(MigrationBeforeTheMove);
            try
            {
                await context.Database.ExecuteSqlRawAsync(InsertOldOwner, hash, now);
                await context.Database.ExecuteSqlRawAsync(
                    InsertOldSession, sessionId, new string('a', 64), now, now.AddHours(48), now.AddDays(7));
                ownerBefore = await ScalarAsync<string>(context, SelectOwner);
            }
            finally
            {
                await migrator.MigrateAsync();
            }
        }

        using var factory = new PenninoApiFactory();
        using var client = factory.CreateGuardedClient();
        var wrong = await client.PostAsJsonAsync("/api/session/login", new { password = "not-the-former-password" });
        var right = await client.PostAsJsonAsync("/api/session/login", new { password = OwnerPassword });
        var protectedRoute = await client.GetAsync("/api/orders");

        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        right.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        protectedRoute.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var check = TestDatabase.CreateContext();
        (await ScalarAsync<string>(check, SelectOwner)).ShouldBe(ownerBefore);
        (await check.Database.SqlQueryRaw<short>(SelectSessionMethod, sessionId).ToListAsync()).ShouldBe([(short)0]);
        (await check.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
        await TestDatabase.RemoveOwnerAsync();
    }

    private static async Task<T> ScalarAsync<T>(DbContext context, string sql) =>
        (await context.Database.SqlQueryRaw<T>(sql).ToListAsync()).Single();

    [GeneratedRegex(@"\b(Drop\w*|Rename\w*|AlterColumn|AlterTable|Sql)\s*\(")]
    private static partial Regex DestructiveCall();
}
