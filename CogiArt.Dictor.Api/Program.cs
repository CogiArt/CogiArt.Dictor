// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Serialization;
using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.AppLink;
using CogiArt.Common.Api.AppLink.SignIn.Linked;
using CogiArt.Common.Api.Auth.Endpoints;
using CogiArt.Common.Api.Auth.Maintenance;
using CogiArt.Common.Api.Confirm;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Hosting;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Common.Api.Llm.Settings;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Common.Api.OwnerNotices;
using CogiArt.Dictor.Api.Application.Masking;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Infrastructure.AppLink;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using CogiArt.Dictor.Api.Infrastructure.Llm.Speech;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Infrastructure.Repositories;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Infrastructure.Time;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Api.Presentation.Mcp;
using CogiArt.Dictor.Api.Presentation.Middleware;
using CogiArt.Dictor.Api.Presentation.Security;
using Microsoft.EntityFrameworkCore;

if (KcKeyRingCheckCommandLine.IsRequested(args))
{
    // First of all: it answers for a release that is not installed yet and must write nothing.
    return await KcKeyRingCheckCommandLine.RunAsync(args, DictorKeyRingCheck.Configure, Console.Out);
}

var isWindowsService = WindowsServiceHosting.IsWindowsService();
var builder = WebApplication.CreateBuilder(WindowsServiceHosting.CreateOptions(args, isWindowsService, AppContext.BaseDirectory));
builder.Services.AddWindowsService();
var secretsDirectory = Environment.GetEnvironmentVariable(SecretFilesConfiguration.DirectoryVariable);
WindowsServiceStartCheck.ThrowIfSecretsDirectoryRelative(secretsDirectory, isWindowsService);
builder.Configuration.AddDictorSecretFiles(secretsDirectory);
var isServer = DictorHostingMode.Read(builder.Configuration) == KcHostingMode.Server;
if (!isServer)
{
    LocalBindingCheck.ThrowUnlessLoopback(builder.Configuration);
}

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
builder.Services.AddDictorRequestErrorHandling();
builder.Services.AddMediator(typeof(Program).Assembly);
builder.Services.AddSingleton(DictorTimeZone.Create(builder.Configuration));
builder.Services.AddSingleton<RunningRounds>();

builder.Services.AddDictorDatabase(builder.Configuration);
builder.Services.AddDictorHealth(isServer);
builder.Services.AddDictorDataProtection(builder.Configuration);
builder.Services.AddDictorOwnerAuthorization();
builder.Services.AddDictorDocuments(builder.Configuration);
builder.Services.AddDictorOrders(builder.Configuration);
builder.Services.AddDictorLlm();
builder.Services.AddDictorMcpTools();

builder.Services.AddCogiArtCommon<DictorDbContext>(options =>
{
    options.SupportedUiLanguages = DictorUiLanguages.All;
    DictorLlmSettings.Apply(options.Llm);
    DictorSpeechSettings.Bind(builder.Configuration, options.Speech);
    DictorMcpSetup.Apply(options.Mcp, builder.Configuration);
    DictorHostingSettings.Apply(options.Hosting, builder.Configuration, options.Mcp.Route);
    DictorAuthSettings.Apply(options.Auth, builder.Configuration);
    DictorAppLinkSettings.Apply(options.AppLink, DictorReturnOrigin.Of(builder.Configuration));
    options.OwnerNotices.Enabled = true;
    if (isServer)
    {
        DictorOutboundGuard.Apply(options.OutboundAddressGuard, builder.Configuration);
    }
});
builder.Services.AddCogiArtCommonSignInLinked<DictorDbContext>();
builder.Services.AddCogiArtCommonAboutMeReader([.. DictorAboutMe.Requested]);
builder.Services.AddCogiArtCommonLlmMasking<DictorMaskValues>();

var app = builder.Build();

if (KcAppTokenCommandLine.IsRequested(args))
{
    // Before the migration: a command never changes the schema beside the running app.
    return await KcAppTokenCommandLine.RunAsync(app.Services, args, Console.Out, Console.Error);
}

if (KcPairingCommandLine.IsRequested(args))
{
    return await KcPairingCommandLine.RunAsync(app.Services, args, Console.In, Console.Out, Console.Error);
}

if (!EF.IsDesignTime)
{
    await using var startupScope = app.Services.CreateAsyncScope();
    await startupScope.ServiceProvider.GetRequiredService<DictorDbContext>().Database.MigrateAsync();
    await startupScope.ServiceProvider.GetRequiredService<LlmProviderPresetSeeder>().SeedAsync(CancellationToken.None);
}

if (!EF.IsDesignTime && KcOwnerCommandLine.IsRequested(args))
{
    return await KcOwnerCommandLine.RunAsync(app.Services, args, Console.Out, Console.Error);
}

var uiFiles = app.FindUiFiles();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
if (!isServer)
{
    app.UseMiddleware<CanonicalLocalHostMiddleware>();
}

app.UseMiddleware<RequestGuardMiddleware>();
app.UseDictorUiFiles(uiFiles);
app.UseAuthentication();
app.UseAuthorization();
app.MapCogiArtCommonAuth();
app.MapDictorMcp();
app.MapDictorHealth();
app.MapControllers();
if (!EF.IsDesignTime)
{
    // After the owner commands: a command run beside the running app must not replace its secret.
    app.MapCogiArtCommonInstanceProof(DictorDataRoot.Resolve(app.Configuration[DictorDataRoot.Key]));
}

app.MapDictorPreferences();
app.MapCogiArtCommonOwnerNotices(OwnerSessionPolicy.Require);
app.MapCogiArtCommonConfirm(OwnerSessionPolicy.Require);
app.MapDictorSpeech();
app.MapDictorLlm();
app.MapDictorAppLink();
app.MapDictorFallbacks(uiFiles);
app.Run();
return 0;
