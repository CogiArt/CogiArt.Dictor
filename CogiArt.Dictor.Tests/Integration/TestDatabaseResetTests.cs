// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace CogiArt.Dictor.Tests.Integration;

public class TestDatabaseResetTests
{
    [Test]
    public void A_reset_reaches_every_table_of_the_model()
    {
        using var context = TestDatabase.CreateContext();
        var entities = context.Model.GetEntityTypes().Where(entity => entity.GetTableName() is not null).ToList();
        var emptied = TestDatabase.ResetSql.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).ToHashSet();

        // CASCADE also empties every table that refers to an emptied one.
        while (entities.Any(entity =>
                   entity.GetForeignKeys().Any(key => emptied.Contains(key.PrincipalEntityType.GetTableName()!))
                   && emptied.Add(entity.GetTableName()!)))
        {
        }

        entities.Select(entity => entity.GetTableName()!).Where(table => !emptied.Contains(table)).ShouldBeEmpty();
    }
}
