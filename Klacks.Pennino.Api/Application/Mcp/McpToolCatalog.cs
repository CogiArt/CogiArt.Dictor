// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The five MCP tools with their descriptions and argument schemas (no other property is accepted). Every token sees the same tools.
/// The writing tools are not read-only and call the configured model (open world); create_draft only adds an order, revise_draft is
/// destructive because its new draft replaces the draft awaiting release and deletes that draft's files. The reading tools are
/// read-only.
/// </summary>
public static class McpToolCatalog
{
    public const string InstructionArgument = "instruction";
    public const string TemplateArgument = "template";
    public const string VerbatimArgument = "verbatim";
    public const string OrderIdArgument = "orderId";
    public const string DraftIdArgument = "draftId";
    public const string JobIdArgument = "jobId";
    public const string StateArgument = "state";
    public const string LimitArgument = "limit";
    public const string StateOpen = "open";
    public const string StateAll = "all";

    private const string CreateDraftSchema = """
        {"type":"object","additionalProperties":false,"required":["instruction"],"properties":{
        "instruction":{"type":"string","minLength":1,"maxLength":20000,"description":"What to write, in your own words; with verbatim true the finished text"},
        "template":{"type":"string","enum":["letter","offer","note","markdown","sheet","slides"],"description":"Preferred template; required with verbatim true (letter, note or markdown)"},
        "verbatim":{"type":"boolean","description":"Take the instruction as the finished text, without the model (default false)"}}}
        """;

    private const string ReviseDraftSchema = """
        {"type":"object","additionalProperties":false,"required":["orderId","instruction"],"properties":{
        "orderId":{"type":"string","format":"uuid"},
        "instruction":{"type":"string","minLength":1,"maxLength":20000,"description":"The change request or the answer to Pennino's question"}}}
        """;

    private const string GetWritingResultSchema = """
        {"type":"object","additionalProperties":false,"required":["jobId"],"properties":{"jobId":{"type":"string","format":"uuid"}}}
        """;

    private const string ListDraftsSchema = """
        {"type":"object","additionalProperties":false,"properties":{
        "state":{"type":"string","enum":["open","all"],"description":"open (default): orders that are open or await an answer; all: also released ones"},
        "limit":{"type":"integer","minimum":1,"maximum":50,"description":"How many orders, newest first (default 20)"}}}
        """;

    private const string GetDraftSchema = """
        {"type":"object","additionalProperties":false,"required":["orderId"],"properties":{
        "orderId":{"type":"string","format":"uuid"},
        "draftId":{"type":"string","format":"uuid","description":"A draft of this order (default: the latest)"}}}
        """;

    public static IReadOnlyList<McpToolDescriptor> All { get; } =
    [
        new(McpToolNames.CreateDraft, McpServerTexts.CreateDraftDescription, Schema(CreateDraftSchema), ReadOnly: false, Destructive: false, OpenWorld: true),
        new(McpToolNames.ReviseDraft, McpServerTexts.ReviseDraftDescription, Schema(ReviseDraftSchema), ReadOnly: false, Destructive: true, OpenWorld: true),
        new(McpToolNames.GetWritingResult, McpServerTexts.GetWritingResultDescription, Schema(GetWritingResultSchema), ReadOnly: true, Destructive: false, OpenWorld: false),
        new(McpToolNames.ListDrafts, McpServerTexts.ListDraftsDescription, Schema(ListDraftsSchema), ReadOnly: true, Destructive: false, OpenWorld: false),
        new(McpToolNames.GetDraft, McpServerTexts.GetDraftDescription, Schema(GetDraftSchema), ReadOnly: true, Destructive: false, OpenWorld: false),
    ];

    private static JsonElement Schema(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
