// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Maximum lengths of stored text columns, including the label and the shown suffix of an MCP access token that the origin marker of a message copies.
/// </summary>
public static class FieldLimits
{
    public const int McpLabelLength = 60;
    public const int McpTokenHashLength = 64;
    public const int McpDisplaySuffixLength = 4;
}
