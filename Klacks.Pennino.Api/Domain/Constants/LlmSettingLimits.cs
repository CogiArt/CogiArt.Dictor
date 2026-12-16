// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Lengths of the model setting: preset key, base URL, model name, the plain API key a request may carry and its encrypted form.
/// </summary>
public static class LlmSettingLimits
{
    public const int PresetLength = 30;
    public const int BaseUrlLength = 500;
    public const int ModelNameLength = 200;
    public const int ApiKeyLength = 1000;
    public const int ProtectedApiKeyLength = 4000;
}
