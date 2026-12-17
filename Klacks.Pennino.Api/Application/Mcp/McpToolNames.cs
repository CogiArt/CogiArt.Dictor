// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The names of the five MCP tools. There are no others: a tool that releases, files, discards, downloads, sends or changes a setting
/// does not exist, and a guard test pins this list.
/// </summary>
public static class McpToolNames
{
    public const string CreateDraft = "create_draft";
    public const string ReviseDraft = "revise_draft";
    public const string GetWritingResult = "get_writing_result";
    public const string ListDrafts = "list_drafts";
    public const string GetDraft = "get_draft";

    public static IReadOnlyList<string> All { get; } = [CreateDraft, ReviseDraft, GetWritingResult, ListDrafts, GetDraft];
}
