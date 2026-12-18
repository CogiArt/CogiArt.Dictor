// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Serialization;
using Klacks.Common.Api.Auth.Endpoints;
using Klacks.Common.Api.Auth.Maintenance;
using Klacks.Common.Api.Core;
using Klacks.Common.Api.Llm.Settings;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Api.Infrastructure.Llm.Speech;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Klacks.Pennino.Api.Infrastructure.Repositories;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Api.Presentation.Hosting;
using Klacks.Pennino.Api.Presentation.Mcp;
using Klacks.Pennino.Api.Presentation.Middleware;
using Klacks.Pennino.Api.Presentation.Security;
using Microsoft.EntityFrameworkCore;

var isWindowsService = WindowsServiceHosting.IsWindowsService();
var builder = WebApplication.CreateBuilder(WindowsServiceHosting.CreateOptions(args, isWindowsService, AppContext.BaseDirectory));
builder.Services.AddWindowsService();
var secretsDirectory = Environment.GetEnvironmentVariable(SecretFilesConfiguration.DirectoryVariable);
WindowsServiceStartCheck.ThrowIfSecretsDirectoryRelative(secretsDirectory, isWindowsService);
builder.Configuration.AddPenninoSecretFiles(secretsDirectory);
LocalBindingCheck.ThrowUnlessLoopback(builder.Configuration);
WindowsServiceStartCheck.ThrowIfUnfit(builder.Configuration, secretsDirectory, isWindowsService);
UploadTempSetup.Prepare(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddPenninoRequestErrorHandling();
builder.Services.AddMediator(typeof(Program).Assembly);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<InstanceSecret>();
builder.Services.AddSingleton<RunningRounds>();

builder.Services.AddPenninoDatabase(builder.Configuration);
builder.Services.AddPenninoHealth();
builder.Services.AddPenninoDataProtection(builder.Configuration);
builder.Services.AddPenninoOwnerAuthorization();
builder.Services.AddPenninoDocuments(builder.Configuration);
builder.Services.AddPenninoOrders(builder.Configuration);
builder.Services.AddPenninoLlm();
builder.Services.AddPenninoMcpTools();
builder.Services.AddKlacksCommon<PenninoDbContext>(options =>
{
    options.SupportedUiLanguages = PenninoUiLanguages.All;
    PenninoLlmSettings.Apply(options.Llm);
    PenninoSpeechSettings.Bind(builder.Configuration, options.Speech);
    PenninoHostingSettings.Apply(options.Hosting);
    PenninoMcpSetup.Apply(options.Mcp, builder.Configuration);
    PenninoAuthSettings.Apply(options.Auth);
});

var app = builder.Build();

if (!EF.IsDesignTime)
{
    await using var startupScope = app.Services.CreateAsyncScope();
    await startupScope.ServiceProvider.GetRequiredService<PenninoDbContext>().Database.MigrateAsync();
    await startupScope.ServiceProvider.GetRequiredService<LlmProviderPresetSeeder>().SeedAsync(CancellationToken.None);
}

if (!EF.IsDesignTime && KcOwnerCommandLine.IsRequested(args))
{
    return await KcOwnerCommandLine.RunAsync(app.Services, args, Console.Out, Console.Error);
}

if (!EF.IsDesignTime)
{
    app.Services.GetRequiredService<InstanceSecret>().Publish();
}

var uiFiles = app.FindUiFiles();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
app.UseMiddleware<CanonicalLocalHostMiddleware>();
app.UseMiddleware<RequestGuardMiddleware>();
app.UsePenninoUiFiles(uiFiles);
app.UseAuthentication();
app.UseAuthorization();
app.MapKlacksCommonAuth();
app.MapPenninoMcp();
app.MapPenninoHealth();
app.MapControllers();
app.MapPenninoPreferences();
app.MapPenninoSpeech();
app.MapPenninoLlm();
app.MapPenninoFallbacks(uiFiles);
app.Run();
return 0;
