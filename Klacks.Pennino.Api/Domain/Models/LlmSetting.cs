// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Models;

/// <summary>
/// The one configured model, in <c>llm_setting</c> (one row): an OpenAI-compatible endpoint, the model name, the preset it came
/// from and the API key encrypted with Data Protection (<see cref="ProtectedApiKey"/>, null without a key). The plain key is never
/// stored. The string form names the type only.
/// </summary>
public class LlmSetting
{
    public int Id { get; set; }

    [MaxLength(LlmSettingLimits.PresetLength)]
    public string Preset { get; set; } = string.Empty;

    [MaxLength(LlmSettingLimits.BaseUrlLength)]
    public string BaseUrl { get; set; } = string.Empty;

    [MaxLength(LlmSettingLimits.ModelNameLength)]
    public string ModelName { get; set; } = string.Empty;

    [MaxLength(LlmSettingLimits.ProtectedApiKeyLength)]
    public string? ProtectedApiKey { get; set; }

    public DateTime UpdatedUtc { get; set; }

    public override string ToString() => nameof(LlmSetting);
}
