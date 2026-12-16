// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Maps the model setting to its answer, without the key.
/// </summary>
public static class LlmSettingsResponses
{
    /// <param name="setting">The stored setting; null when none is configured</param>
    public static LlmSettingsResponse From(LlmSetting? setting) =>
        setting is null
            ? new LlmSettingsResponse(false, LlmPresets.ProviderKind, null, null, null, false, LlmPresets.All)
            : new LlmSettingsResponse(
                true,
                LlmPresets.ProviderKind,
                setting.Preset,
                setting.BaseUrl,
                setting.ModelName,
                !string.IsNullOrEmpty(setting.ProtectedApiKey),
                LlmPresets.All);
}
