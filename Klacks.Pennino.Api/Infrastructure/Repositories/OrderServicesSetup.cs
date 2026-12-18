// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Attachments;
using Klacks.Pennino.Api.Infrastructure.Files;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Registers orders, drafts, attachments (reader and intake), the owner's details, the file store, the round and draft services and the release path. The release service and the filer are
/// registered here and used only by the release command handler (see <c>ReleaseAccessGuardTests</c>).
/// </summary>
public static class OrderServicesSetup
{
    /// <param name="services">The service collection</param>
    /// <param name="configuration">Supplies the section <c>Files</c> and the data root (default of the file store folder)</param>
    public static IServiceCollection AddPenninoOrders(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<FileStoreSettings>(configuration.GetSection(FileStoreSettings.SectionName));
        services.PostConfigure<FileStoreSettings>(settings => settings.Root =
            PenninoDataRoot.PathOf(settings.Root, configuration[PenninoDataRoot.Key], PenninoDataRoot.FilesFolder));
        services.AddSingleton<IFileStore, LocalFileStore>();
        services.AddScoped<IOwnerProfileRepository, OwnerProfileRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDraftRepository, DraftRepository>();
        services.AddScoped<IFilingReader, FilingReader>();
        services.AddScoped<IFilingWriter, FilingWriter>();
        services.AddScoped<IDraftReleaseService, DraftReleaseService>();
        services.AddScoped<WordContentBuilder>();
        services.AddScoped<DraftPipeline>();
        services.AddScoped<DroppedDraftFiles>();
        services.AddScoped<OrderRoundService>();
        services.AddScoped<ToolOriginCheck>();
        services.AddSingleton<IAttachmentReader, AttachmentReader>();
        services.AddScoped<AttachmentIntake>();
        return services;
    }
}
