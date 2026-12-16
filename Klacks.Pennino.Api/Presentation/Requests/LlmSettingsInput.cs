// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Presentation.Requests;

public sealed class LlmSettingsInput
{
    [StringLength(LlmSettingLimits.PresetLength)]
    public string? Preset { get; init; }

    [StringLength(LlmSettingLimits.BaseUrlLength)]
    public string? BaseUrl { get; init; }

    [StringLength(LlmSettingLimits.ModelNameLength)]
    public string? ModelName { get; init; }

    [StringLength(LlmSettingLimits.ApiKeyLength)]
    public string? ApiKey { get; init; }

    public override string ToString() => nameof(LlmSettingsInput);
}
