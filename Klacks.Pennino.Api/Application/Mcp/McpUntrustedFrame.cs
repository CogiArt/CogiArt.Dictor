// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Nodes;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The fixed frame around every successful tool result, because it carries text that did not come from the calling tool (order texts,
/// Pennino's questions, draft texts and fields, file names): <c>{"untrustedExternalContent": true, "notice": ..., "data": ...}</c>, in
/// that order, so a cut at the length limit can only shorten the data.
/// </summary>
public static class McpUntrustedFrame
{
    public const string FlagKey = "untrustedExternalContent";
    public const string NoticeKey = "notice";
    public const string DataKey = "data";

    /// <param name="data">The result data</param>
    public static JsonObject Wrap(JsonNode? data) => new()
    {
        [FlagKey] = true,
        [NoticeKey] = McpServerTexts.UntrustedContentNotice,
        [DataKey] = data,
    };
}
