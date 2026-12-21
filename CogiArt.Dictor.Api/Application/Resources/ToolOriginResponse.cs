// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// The origin marker of an owner text an external AI tool wrote over MCP, as the UI shows it ("über Claude Code (…abcd)"). It never
/// carries the token id.
/// </summary>
/// <param name="Label">The token's label at the time of writing</param>
/// <param name="DisplaySuffix">The token's last four characters</param>
public sealed record ToolOriginResponse(string Label, string DisplaySuffix);
