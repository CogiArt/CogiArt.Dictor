// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth.Accounts;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Mcp;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Common.Api.Preferences;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core context of CogiArt.Dictor (PostgreSQL, snake case names): the orders with their texts,
/// attachments, drafts, draft files and filings, the owner's details, the owner's display preferences (theme, UI language) of CogiArt.Common, tied to the owner row (cascade), and the speech, LLM, MCP and Auth tables of CogiArt.Common (the owner, its sessions, recovery codes, sign-in log and brake counters; providers, models, model sync log, model per task; the access tokens of external AI tools, with Dictor's check that the stored hash is 64 lower-case hex characters; the one row of the app Dictor is linked to; the sessions opened through that app, the mark of its sign-out and the sign-outs still to be delivered; the security notices to the owner). A filing keeps its draft (restrict), so a released letter cannot vanish with its order.
/// </summary>
/// <param name="options">Provider and connection configuration</param>
public class DictorDbContext(DbContextOptions<DictorDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderMessage> OrderMessages => Set<OrderMessage>();

    public DbSet<OrderAttachment> OrderAttachments => Set<OrderAttachment>();

    public DbSet<Draft> Drafts => Set<Draft>();

    public DbSet<DraftFile> DraftFiles => Set<DraftFile>();

    public DbSet<Filing> Filings => Set<Filing>();

    public DbSet<OwnerProfile> OwnerProfiles => Set<OwnerProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyCogiArtCommonConfigurations(CogiArtCommonAreas.Llm | CogiArtCommonAreas.Mcp | CogiArtCommonAreas.Auth | CogiArtCommonAreas.AppLinkLinked
            | CogiArtCommonAreas.SignInLinked | CogiArtCommonAreas.OwnerNotices | CogiArtCommonAreas.LlmDailyUsage);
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
