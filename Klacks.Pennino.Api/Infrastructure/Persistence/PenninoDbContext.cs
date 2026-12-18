// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.Mcp;
using Klacks.Common.Api.Mcp.Tokens;
using Klacks.Common.Api.Preferences;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core context of Klacks.Pennino (PostgreSQL, snake case names): the owner and its sessions, and the orders with their texts,
/// attachments, drafts, draft files and filings, the owner's details, the owner's display preferences (theme, UI language) of Klacks.Common, tied to the owner row (cascade), and the speech, LLM and MCP tables of Klacks.Common (providers, models, model sync log, model per task; the access tokens of external AI tools, with Pennino's check that the stored hash is 64 lower-case hex characters). A filing keeps its draft (restrict), so a released letter cannot vanish with its order.
/// </summary>
/// <param name="options">Provider and connection configuration</param>
public class PenninoDbContext(DbContextOptions<PenninoDbContext> options) : DbContext(options)
{
    public DbSet<OwnerAccount> OwnerAccounts => Set<OwnerAccount>();

    public DbSet<OwnerSession> OwnerSessions => Set<OwnerSession>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderMessage> OrderMessages => Set<OrderMessage>();

    public DbSet<OrderAttachment> OrderAttachments => Set<OrderAttachment>();

    public DbSet<Draft> Drafts => Set<Draft>();

    public DbSet<DraftFile> DraftFiles => Set<DraftFile>();

    public DbSet<Filing> Filings => Set<Filing>();

    public DbSet<OwnerProfile> OwnerProfiles => Set<OwnerProfile>();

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

        modelBuilder.ApplyKlacksCommonConfigurations(KlacksCommonAreas.Llm | KlacksCommonAreas.Mcp);
        modelBuilder.Entity<OwnerPreference>()
            .HasOne<OwnerAccount>()
            .WithOne()
            .HasForeignKey<OwnerPreference>(preference => preference.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        ConfigureOrders(modelBuilder);

        modelBuilder.Entity<OwnerProfile>(entity =>
        {
            entity.ToTable(
                OrderTables.OwnerProfile,
                table => table.HasCheckConstraint(OrderTables.OwnerProfileSingleRowName, OrderTables.OwnerProfileSingleRow));
            entity.Property(profile => profile.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<McpAccessToken>(entity => entity.ToTable(
            McpTables.AccessToken,
            table => table.HasCheckConstraint(McpTokenHashCheck.Name, McpTokenHashCheck.Sql)));
    }

    private static void ConfigureOrders(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable(OrderTables.Order);
            entity.Property(order => order.Id).ValueGeneratedNever();
            entity.HasIndex(order => order.CreatedUtc);
        });

        modelBuilder.Entity<OrderMessage>(entity =>
        {
            entity.ToTable(OrderTables.Message);
            entity.Property(message => message.Id).ValueGeneratedNever();
            entity.HasIndex(message => new { message.OrderId, message.Round, message.Author }).IsUnique().HasDatabaseName(OrderTables.MessageRoundIndex);
            entity.HasOne<Order>().WithMany().HasForeignKey(message => message.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderAttachment>(entity =>
        {
            entity.ToTable(OrderTables.Attachment);
            entity.Property(attachment => attachment.Id).ValueGeneratedNever();
            entity.HasIndex(attachment => new { attachment.OrderId, attachment.Round, attachment.Position })
                .IsUnique()
                .HasDatabaseName(OrderTables.AttachmentPositionIndex);
            entity.HasOne<Order>().WithMany().HasForeignKey(attachment => attachment.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Draft>(entity =>
        {
            entity.ToTable(OrderTables.Draft);
            entity.Property(draft => draft.Id).ValueGeneratedNever();
            entity.HasIndex(draft => new { draft.OrderId, draft.Round }).IsUnique().HasDatabaseName(OrderTables.DraftRoundIndex);
            entity.HasOne<Order>().WithMany().HasForeignKey(draft => draft.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DraftFile>(entity =>
        {
            entity.ToTable(OrderTables.DraftFile);
            entity.Property(file => file.Id).ValueGeneratedNever();
            entity.Property(file => file.Sha256).IsFixedLength();
            entity.HasIndex(file => new { file.DraftId, file.Kind }).IsUnique().HasDatabaseName(OrderTables.DraftFileKindIndex);
            entity.HasOne<Draft>().WithMany().HasForeignKey(file => file.DraftId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Filing>(entity =>
        {
            entity.ToTable(OrderTables.Filing);
            entity.Property(filing => filing.Id).ValueGeneratedNever();
            entity.Property(filing => filing.Sha256).IsFixedLength();
            entity.HasIndex(filing => filing.DraftId).IsUnique().HasDatabaseName(OrderTables.FilingDraftIndex);
            entity.HasOne<Draft>().WithMany().HasForeignKey(filing => filing.DraftId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
