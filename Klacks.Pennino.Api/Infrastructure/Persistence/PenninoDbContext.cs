// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core context of Klacks.Pennino (PostgreSQL, snake case names).
/// </summary>
/// <param name="options">Provider and connection configuration</param>
public class PenninoDbContext(DbContextOptions<PenninoDbContext> options) : DbContext(options)
{
    public DbSet<OwnerAccount> OwnerAccounts => Set<OwnerAccount>();

    public DbSet<OwnerSession> OwnerSessions => Set<OwnerSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OwnerAccount>(entity =>
        {
            entity.ToTable(
                OwnerSessionCheckConstraints.OwnerTable,
                table => table.HasCheckConstraint(OwnerSessionCheckConstraints.OwnerSingleRowName, OwnerSessionCheckConstraints.OwnerSingleRow));
            entity.Property(owner => owner.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<OwnerSession>(entity =>
        {
            entity.ToTable(OwnerSessionCheckConstraints.Table, table =>
            {
                table.HasCheckConstraint(OwnerSessionCheckConstraints.ExpiryName, OwnerSessionCheckConstraints.Expiry);
                table.HasCheckConstraint(OwnerSessionCheckConstraints.TokenHashName, OwnerSessionCheckConstraints.TokenHash);
            });
            entity.Property(session => session.Id).ValueGeneratedNever();
            entity.Property(session => session.TokenHash).IsFixedLength();
            entity.HasIndex(session => session.TokenHash).IsUnique().HasDatabaseName(OwnerSessionCheckConstraints.TokenHashIndexName);
            entity.HasIndex(session => session.OwnerId).HasDatabaseName(OwnerSessionCheckConstraints.OwnerIndexName);
            entity.HasOne<OwnerAccount>()
                .WithMany()
                .HasForeignKey(session => session.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
