// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Stores the model setting: checks preset, base URL (absolute http or https; local addresses allowed) and model name, and keeps,
/// removes or replaces the key, which is stored only encrypted. A missing key keeps the stored one only while scheme, host and port
/// stay the same; a new host without a new key drops it, so a key is never sent to a host it was not entered for.
/// </summary>
/// <param name="settings">Reads and writes the setting</param>
/// <param name="protector">Encrypts the key</param>
/// <param name="time">The change time</param>
/// <param name="logger">Records the change without the key</param>
public sealed class SaveLlmSettingsCommandHandler(
    ILlmSettingsRepository settings,
    ISecretProtector protector,
    TimeProvider time,
    ILogger<SaveLlmSettingsCommandHandler> logger) : IRequestHandler<SaveLlmSettingsCommand, Outcome<LlmSettingsResponse>>
{
    public async Task<Outcome<LlmSettingsResponse>> Handle(SaveLlmSettingsCommand request, CancellationToken cancellationToken)
    {
        var preset = string.IsNullOrWhiteSpace(request.Preset) ? LlmPresets.Custom : request.Preset.Trim();
        if (!LlmPresets.IsKnown(preset))
        {
            return Outcome<LlmSettingsResponse>.Fail(ErrorCodes.UnknownPreset);
        }

        if (!LlmBaseUrl.TryNormalize(request.BaseUrl, out var baseUrl) || baseUrl.Length > LlmSettingLimits.BaseUrlLength)
        {
            return Outcome<LlmSettingsResponse>.Fail(ErrorCodes.InvalidBaseUrl);
        }

        var modelName = request.ModelName?.Trim() ?? string.Empty;
        if (modelName.Length == 0 || modelName.Length > LlmSettingLimits.ModelNameLength)
        {
            return Outcome<LlmSettingsResponse>.Fail(ErrorCodes.InvalidModelName);
        }

        var stored = await settings.FindAsync(cancellationToken);
        var setting = new LlmSetting
        {
            Id = SingleRowIds.LlmSetting,
            Preset = preset,
            BaseUrl = baseUrl,
            ModelName = modelName,
            ProtectedApiKey = request.ApiKey switch
            {
                null when SameHost(stored, baseUrl) => stored!.ProtectedApiKey,
                null => null,
                _ when string.IsNullOrWhiteSpace(request.ApiKey) => null,
                _ => protector.Protect(request.ApiKey.Trim()),
            },
            UpdatedUtc = time.GetUtcNow().UtcDateTime,
        };
        await settings.SaveAsync(setting, cancellationToken);
        logger.LogInformation("Model setting saved (preset {Preset}, key stored: {HasKey})", preset, setting.ProtectedApiKey is not null);
        return Outcome<LlmSettingsResponse>.Ok(LlmSettingsResponses.From(setting));
    }

    private static bool SameHost(LlmSetting? stored, string baseUrl) =>
        stored is not null
        && Uri.TryCreate(stored.BaseUrl, UriKind.Absolute, out var storedUri)
        && Uri.TryCreate(baseUrl, UriKind.Absolute, out var newUri)
        && Uri.Compare(storedUri, newUri, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
}
