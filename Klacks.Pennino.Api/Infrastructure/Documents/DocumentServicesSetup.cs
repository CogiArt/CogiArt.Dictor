// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Infrastructure.Files;
using Klacks.Pennino.Api.Infrastructure.Preview;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Registers the document pipeline: Markdown parser, Word, Excel and PowerPoint renderers with their validation gate and the LibreOffice preview
/// converter (a singleton, so its one-at-a-time lock covers the whole process) with its work folders and their periodic sweep.
/// </summary>
public static class DocumentServicesSetup
{
    /// <param name="services">The service collection</param>
    /// <param name="configuration">Supplies the sections <c>Letter</c> and <c>Preview</c> and the data root (default of the profile and work folders)</param>
    public static IServiceCollection AddPenninoDocuments(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LetterSettings>(configuration.GetSection(LetterSettings.SectionName));
        services.Configure<PreviewSettings>(configuration.GetSection(PreviewSettings.SectionName));
        services.PostConfigure<PreviewSettings>(settings =>
        {
            settings.ProfilePath =
                PenninoDataRoot.PathOf(settings.ProfilePath, configuration[PenninoDataRoot.Key], PenninoDataRoot.LibreOfficeProfileFolder);
            settings.WorkPath = PenninoDataRoot.PathOf(settings.WorkPath, configuration[PenninoDataRoot.Key], PenninoDataRoot.PreviewWorkFolder);
        });
        services.AddSingleton<IContentParser, MarkdownBlockParser>();
        services.AddSingleton<OpenXmlValidationGate>();
        services.AddSingleton<IDocumentRenderer, WordLetterRenderer>();
        services.AddSingleton<IWorkbookRenderer, ExcelWorkbookRenderer>();
        services.AddSingleton<IDeckRenderer, PowerPointDeckRenderer>();
        services.AddSingleton<PreviewWorkFolders>();
        services.AddSingleton<IPreviewConverter, LibreOfficePreviewConverter>();
        services.AddHostedService<PreviewWorkFolderSweeper>();
        return services;
    }
}
