// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Infrastructure.AppLink;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Presentation.Security;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// What <c>--check-key-ring</c> needs of Dictor: the server asks a new release with it, before the switch, whether it opens the key ring and
/// the secrets of this installation. It uses the methods of the start, and only those that write nothing.
/// </summary>
public static class DictorKeyRingCheck
{
    /// <param name="builder">The builder of the check; its host is never started</param>
    /// <param name="check">Receives the hosting mode, the key ring folder, the purposes of the stored secrets and the database</param>
    public static void Configure(WebApplicationBuilder builder, KcKeyRingCheckSetup check)
    {
        var configuration = builder.Configuration;
        configuration.AddDictorSecretFiles();
        builder.Services.AddDictorDataProtection(configuration);
        DictorHostingSettings.Apply(check.Hosting, configuration, check.Common.Mcp.Route);
        DictorLlmSettings.Apply(check.Common.Llm);
        DictorAuthSettings.Apply(check.Common.Auth, configuration);
        DictorAppLinkSettings.Apply(check.Common.AppLink, returnOrigin: null);
        check.ConnectionString = configuration.GetConnectionString(DictorDatabaseSetup.ConnectionStringName);
    }
}
