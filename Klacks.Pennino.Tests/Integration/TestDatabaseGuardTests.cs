// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace Klacks.Pennino.Tests.Integration;

[TestFixture]
public class TestDatabaseGuardTests
{
    private const string ServerPart = "Host=localhost;Port=5434;Username=postgres;Password=admin";

    [TestCase("Database=pennino")]
    [TestCase("Database=klacks")]
    [TestCase("Database=Pennino_Test")]
    [TestCase("Database=PENNINO_TEST")]
    [TestCase("Database=pennino_test2")]
    [TestCase("Database=pennino_test_copy")]
    [TestCase("Database=")]
    [TestCase("")]
    public void Any_other_database_is_refused_before_a_statement(string databasePart)
    {
        var exception = Should.Throw<InvalidOperationException>(() => TestDatabaseGuard.Require($"{ServerPart};{databasePart}"));

        exception.Message.ShouldContain(TestDatabaseGuard.RequiredDatabaseName);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("this is = not ; a = valid ;; connection string")]
    public void An_empty_or_unparsable_string_is_refused(string? connectionString)
    {
        Should.Throw<InvalidOperationException>(() => TestDatabaseGuard.Require(connectionString));
    }

    [TestCase("Database=pennino_test")]
    [TestCase("Database= pennino_test ")]
    public void The_test_database_is_accepted(string databasePart)
    {
        var accepted = TestDatabaseGuard.Require($"{ServerPart};{databasePart}");

        new Npgsql.NpgsqlConnectionStringBuilder(accepted).Database.ShouldBe(TestDatabaseGuard.RequiredDatabaseName);
    }

    [Test]
    public void The_accessor_every_test_uses_names_the_test_database()
    {
        new Npgsql.NpgsqlConnectionStringBuilder(TestDatabase.ConnectionString).Database
            .ShouldBe(TestDatabaseGuard.RequiredDatabaseName);
    }
}
