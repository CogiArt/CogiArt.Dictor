// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Npgsql;
using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Pennino opens only databases whose name starts with <c>pennino</c>: the start gate refuses every other name, and every connection
/// string shipped in the API settings names such a database.
/// </summary>
[TestFixture]
public class DatabaseNameGuardTests
{
    private const string ServerPart = "Host=localhost;Port=5434;Username=postgres;Password=admin";
    private const string ConnectionStringsSection = "ConnectionStrings";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    [TestCase("Database=klacks")]
    [TestCase("Database=distill")]
    [TestCase("Database=postgres")]
    [TestCase("Database=Pennino")]
    [TestCase("Database=xpennino")]
    [TestCase("Database=")]
    [TestCase("")]
    public void The_start_gate_refuses_any_other_database(string databasePart)
    {
        var exception = Should.Throw<InvalidOperationException>(() => PenninoDatabaseName.Require($"{ServerPart};{databasePart}"));

        exception.Message.ShouldContain(PenninoDatabaseName.RequiredPrefix);
    }

    [TestCase(null)]
    [TestCase("   ")]
    [TestCase("this is = not ; a = valid ;; connection string")]
    public void The_start_gate_refuses_an_empty_or_unparsable_string(string? connectionString)
    {
        Should.Throw<InvalidOperationException>(() => PenninoDatabaseName.Require(connectionString));
    }

    [TestCase("Database=pennino")]
    [TestCase("Database=pennino_test")]
    public void The_start_gate_accepts_a_pennino_database(string databasePart)
    {
        PenninoDatabaseName.Require($"{ServerPart};{databasePart}").ShouldBe($"{ServerPart};{databasePart}");
    }

    [Test]
    public void Every_shipped_connection_string_names_a_pennino_database()
    {
        var connectionStrings = RepositoryPaths.ApiSettingsFiles()
            .SelectMany(path =>
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path), JsonOptions);
                return document.RootElement.TryGetProperty(ConnectionStringsSection, out var section)
                    ? section.EnumerateObject().Select(property => property.Value.GetString() ?? string.Empty).ToList()
                    : [];
            })
            .ToList();

        connectionStrings.ShouldNotBeEmpty();
        connectionStrings
            .Select(value => new NpgsqlConnectionStringBuilder(value).Database ?? string.Empty)
            .Where(database => !database.StartsWith(PenninoDatabaseName.RequiredPrefix, StringComparison.Ordinal))
            .ShouldBeEmpty();
    }
}
