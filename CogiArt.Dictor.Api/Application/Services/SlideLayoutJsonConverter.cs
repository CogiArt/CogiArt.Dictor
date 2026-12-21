// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Writes a slide layout in camelCase (<c>"twoColumn"</c>), the spelling the model answers with, in the stored fields and in the API.
/// </summary>
public sealed class SlideLayoutJsonConverter() : JsonStringEnumConverter<SlideLayout>(JsonNamingPolicy.CamelCase, allowIntegerValues: false);
