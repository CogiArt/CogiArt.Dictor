// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Klacks.Common.Api.Core;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Tokens created before the move to the MCP area of Klacks.Common keep working after it: the test database is taken back to the
/// migration before the move, three tokens are written in Pennino's former shape (visibility 0 and 1, one revoked; the hash is the
/// SHA-256 of the token string as Pennino stored it), the database is migrated to the head, and then the two active tokens sign in on
/// <c>/mcp</c> with their unchanged strings, keep their ids, labels and suffixes, get the one owner and their visibility as scope, and the
/// revoked one stays refused. Going back writes the scope back as visibility. Each test leaves the database at the head, also when it
/// fails half way.
/// </summary>
[TestFixture]
public class McpTokenMigrationTests
{
    private const string MigrationBeforeTheMove = "20261217211736_LlmArea";
    private const string InsertOldToken =
        "INSERT INTO mcp_access_token (id, label, token_hash, display_suffix, visibility, created_utc, expires_utc) " +
        "VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6})";
    private const string SelectVisibility = "SELECT visibility AS \"Value\" FROM mcp_access_token WHERE id = {0}";
    private const string RevokeOldToken = "UPDATE mcp_access_token SET revoked_utc = {0} WHERE id = {1}";
    private const short OwnOrdersVisibility = 0;
    private const short AllOrdersVisibility = 1;
    private const int TokenCharacters = 43;
    private const int SuffixLength = 4;
    private const int LifetimeDays = 90;

    [Test]
    public async Task A_token_created_before_the_migration_signs_in_after_it()
    {
        await TestDatabase.ResetAsync();
        var own = OldToken('o');
        var all = OldToken('a');
        var revoked = OldToken('r');
        var ownId = Guid.NewGuid();
        var allId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using (var context = TestDatabase.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(MigrationBeforeTheMove);
            try
            {
                await InsertAsync(context, ownId, "Claude Code", own, OwnOrdersVisibility, now, null);
                await InsertAsync(context, allId, "Claude Desktop", all, AllOrdersVisibility, now, null);
                await InsertAsync(context, Guid.NewGuid(), "Old tool", revoked, OwnOrdersVisibility, now, now);
            }
            finally
            {
                await migrator.MigrateAsync();
            }
        }

        using var factory = new PenninoApiFactory();
        using var owner = await factory.CreateSignedInClientAsync();
        using var tool = factory.CreateClient();

        (await tool.SendAsync(McpApi.RawPost(own, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await tool.SendAsync(McpApi.RawPost(all, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await tool.SendAsync(McpApi.RawPost(revoked, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var tokens = (await OrderApi.GetJsonAsync(owner, McpApi.TokensPath)).EnumerateArray().ToList();
        tokens.Count.ShouldBe(3);
        Entry(tokens, ownId).GetProperty("scope").GetString().ShouldBe(McpScopes.OwnOrders);
        Entry(tokens, ownId).GetProperty("label").GetString().ShouldBe("Claude Code");
        Entry(tokens, ownId).GetProperty("displaySuffix").GetString().ShouldBe(own[^SuffixLength..]);
        Entry(tokens, allId).GetProperty("scope").GetString().ShouldBe(McpScopes.AllOrders);

        await using var check = TestDatabase.CreateContext();
        (await check.Database.SqlQueryRaw<int>("SELECT DISTINCT owner_id AS \"Value\" FROM mcp_access_token").ToListAsync())
            .ShouldBe([SingleOwnerId.OwnerId]);
        (await check.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task Going_back_writes_the_scope_back_as_visibility()
    {
        await TestDatabase.ResetAsync();
        var ownId = Guid.NewGuid();
        var allId = Guid.NewGuid();
        await using var context = TestDatabase.CreateContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(MigrationBeforeTheMove);
        try
        {
            await InsertAsync(context, ownId, "Claude Code", OldToken('o'), OwnOrdersVisibility, DateTime.UtcNow, null);
            await InsertAsync(context, allId, "Claude Desktop", OldToken('a'), AllOrdersVisibility, DateTime.UtcNow, null);
            await migrator.MigrateAsync();
            await migrator.MigrateAsync(MigrationBeforeTheMove);

            (await VisibilityAsync(context, ownId)).ShouldBe(OwnOrdersVisibility);
            (await VisibilityAsync(context, allId)).ShouldBe(AllOrdersVisibility);
        }
        finally
        {
            await migrator.MigrateAsync();
        }
    }

    private static async Task<short> VisibilityAsync(DbContext context, Guid id) =>
        (await context.Database.SqlQueryRaw<short>(SelectVisibility, id).ToListAsync()).Single();

    private static JsonElement Entry(IEnumerable<JsonElement> tokens, Guid id) =>
        tokens.Single(token => token.GetProperty("id").GetString() == id.ToString());

    private static string OldToken(char fill) => McpDefaults.TokenPrefix + new string(fill, TokenCharacters - SuffixLength) + "Xy-_";

    private static async Task InsertAsync(
        DbContext context, Guid id, string label, string token, short visibility, DateTime createdUtc, DateTime? revokedUtc)
    {
        await context.Database.ExecuteSqlRawAsync(
            InsertOldToken,
            id,
            label,
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token))),
            token[^SuffixLength..],
            visibility,
            createdUtc,
            createdUtc.AddDays(LifetimeDays));
        if (revokedUtc is { } revoked)
        {
            await context.Database.ExecuteSqlRawAsync(RevokeOldToken, revoked, id);
        }
    }
}
