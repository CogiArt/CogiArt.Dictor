// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Confirm;
using CogiArt.Dictor.Api.Application.Confirm;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Attachments;
using CogiArt.Dictor.Api.Infrastructure.Files;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Registers orders, drafts, attachments (reader and intake), the owner's details, the file store, the round and draft services and the release path. The release service and the filer are
/// registered here and used only by the release command handler (see <c>ReleaseAccessGuardTests</c>).
/// </summary>
public static class OrderServicesSetup
{
    /// <param name="services">The service collection</param>
    /// <param name="configuration">Supplies the section <c>Files</c> and the data root (default of the file store folder)</param>
    public static IServiceCollection AddDictorOrders(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<FileStoreSettings>(configuration.GetSection(FileStoreSettings.SectionName));
        services.PostConfigure<FileStoreSettings>(settings => settings.Root =
            DictorDataRoot.PathOf(settings.Root, configuration[DictorDataRoot.Key], DictorDataRoot.FilesFolder));
        services.AddSingleton<IFileStore, LocalFileStore>();
        services.AddScoped<IOwnerProfileRepository, OwnerProfileRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IConversationExpiry, ConversationExpiry>();
        services.AddHostedService<ConversationExpiryService>();
        services.AddScoped<IDraftRepository, DraftRepository>();
        services.AddScoped<IFilingReader, FilingReader>();
        services.AddScoped<IFilingWriter, FilingWriter>();
        services.AddScoped<IDraftReleaseService, DraftReleaseService>();
        services.AddScoped<WordContentBuilder>();
        services.AddScoped<OwnerHouseDetails>();
        services.AddScoped<DraftPipeline>();
        services.AddScoped<DroppedDraftFiles>();
        services.AddScoped<OrderRoundService>();
        services.AddScoped<ToolOriginCheck>();
        services.AddSingleton<InsertedValuesConsents>();
        services.AddScoped<IKcConfirmSource, DictorConfirmSource>();
        services.AddSingleton<IAttachmentReader, AttachmentReader>();
        services.AddScoped<AttachmentIntake>();
        return services;
    }
}
