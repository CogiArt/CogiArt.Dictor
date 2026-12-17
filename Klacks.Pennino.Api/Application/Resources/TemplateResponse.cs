// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One template of <c>GET api/templates</c>; the UI looks up name and description with the i18n keys.
/// </summary>
public sealed record TemplateResponse(string Key, DraftFormat Format, string NameKey, string DescriptionKey, bool VerbatimAllowed);
