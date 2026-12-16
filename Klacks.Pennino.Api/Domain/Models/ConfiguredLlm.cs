// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Domain.Models;

/// <summary>
/// The provider client of the configured model and its model name.
/// </summary>
/// <param name="Provider">The configured provider client</param>
/// <param name="ApiModelId">The provider-side model name</param>
public sealed record ConfiguredLlm(ILLMProvider Provider, string ApiModelId);
