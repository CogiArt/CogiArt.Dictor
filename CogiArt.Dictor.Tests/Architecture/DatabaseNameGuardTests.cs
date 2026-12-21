// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Npgsql;
using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// Dictor opens only databases whose name starts with <c>dictor</c>: the start gate refuses every other name, and every connection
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
    [TestCase("Database=auditus")]
    [TestCase("Database=postgres")]
    [TestCase("Database=Dictor")]
    [TestCase("Database=xdictor")]
    [TestCase("Database=")]
    [TestCase("")]
    public void The_start_gate_refuses_any_other_database(string databasePart)
    {
        var exception = Should.Throw<InvalidOperationException>(() => DictorDatabaseName.Require($"{ServerPart};{databasePart}"));

        exception.Message.ShouldContain(DictorDatabaseName.RequiredPrefix);
    }

    [TestCase(null)]
    [TestCase("   ")]
    [TestCase("this is = not ; a = valid ;; connection string")]
    public void The_start_gate_refuses_an_empty_or_unparsable_string(string? connectionString)
    {
        Should.Throw<InvalidOperationException>(() => DictorDatabaseName.Require(connectionString));
    }

    [TestCase("Database=dictor")]
    [TestCase("Database=dictor_test")]
    public void The_start_gate_accepts_a_dictor_database(string databasePart)
    {
        DictorDatabaseName.Require($"{ServerPart};{databasePart}").ShouldBe($"{ServerPart};{databasePart}");
    }

    [Test]
    public void Every_shipped_connection_string_names_a_dictor_database()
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
            .Where(database => !database.StartsWith(DictorDatabaseName.RequiredPrefix, StringComparison.Ordinal))
            .ShouldBeEmpty();
    }
}
