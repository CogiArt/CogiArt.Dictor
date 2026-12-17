// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech.Cloud;
using Klacks.Common.Api.Speech.Correction;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// Registers Pennino's ports of the speech area of Klacks.Common: the cloud providers and the correction model, both from Pennino's
/// one model setting. Must run before <c>AddKlacksCommon</c>, which adds its defaults only where nothing is registered.
/// </summary>
public static class SpeechServicesSetup
{
    public static IServiceCollection AddPenninoSpeechPorts(this IServiceCollection services)
    {
        services.AddScoped<ICloudSpeechProviderSource, PenninoCloudSpeechProviders>();
        services.AddScoped<ISpeechCorrectionModelResolver, PenninoSpeechCorrectionModelResolver>();
        return services;
    }
}
