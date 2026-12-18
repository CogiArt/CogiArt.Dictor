// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using Klacks.Common.Api.Mcp.Tools;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// Texts that reach a model never call the person "owner", so the model cannot copy the role word into a document: every embedded
/// prompt resource (outside its <c>internal_words</c> list), the full system prompt with the template catalogue, a built planning
/// message with its retry, and the texts of the MCP server.
/// </summary>
[TestFixture]
public partial class ModelFacingWordingTests
{
    private const string KnowledgePrefix = "Pennino.Knowledge.";
    private const string RoleWord = "owner";

    [Test]
    public void Every_embedded_prompt_has_no_role_word_outside_its_internal_word_list()
    {
        var assembly = typeof(PlanPrompt).Assembly;
        var names = assembly.GetManifestResourceNames().Where(name => name.StartsWith(KnowledgePrefix, StringComparison.Ordinal)).ToList();
        names.ShouldNotBeEmpty();

        foreach (var name in names)
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            Visible(reader.ReadToEnd()).ShouldNotContain(RoleWord, Case.Insensitive, name);
        }
    }

    [Test]
    public void The_system_prompt_names_the_rule_and_has_no_role_word_outside_the_list()
    {
        PlanPrompt.Text.ShouldContain("## Internal words never go into the document");
        PlanPrompt.Text.ShouldContain("<internal_words>");
        Visible(PlanPrompt.Text).ShouldNotContain(RoleWord, Case.Insensitive);
    }

    [Test]
    public void The_template_descriptions_have_no_role_word()
    {
        foreach (var template in TemplateCatalog.All)
        {
            template.ModelDescription.ShouldNotContain(RoleWord, Case.Insensitive, template.Key);
        }
    }

    [Test]
    public void A_built_planning_message_and_its_retry_have_no_role_word()
    {
        var request = new PlanningRequest(
            Guid.NewGuid(),
            [
                new ConversationEntry(MessageAuthor.Owner, "Brief an die Beispiel AG"),
                new ConversationEntry(MessageAuthor.Pennino, "Welcher Termin?"),
                new ConversationEntry(MessageAuthor.Owner, "Montag"),
            ],
            new Draft { TemplateKey = "letter", FieldsJson = """{"subject":"Termin"}""", Body = "Text" },
            "letter",
            "de",
            "CH",
            new DateOnly(2026, 12, 18),
            [new AttachmentText(1, "a.txt", "Inhalt", true)]);

        var message = PlanningMessage.Build(request);
        var retry = PlanningMessage.Retry(message, "{}", "The answer was empty.");

        message.ShouldNotContain(RoleWord, Case.Insensitive);
        retry.ShouldNotContain(RoleWord, Case.Insensitive);
    }

    [Test]
    public void The_texts_of_the_mcp_server_have_no_role_word()
    {
        string[] texts =
        [
            McpServerTexts.Instructions,
            McpServerTexts.CreateDraftDescription,
            McpServerTexts.ReviseDraftDescription,
            McpServerTexts.GetWritingResultDescription,
            McpServerTexts.ListDraftsDescription,
            McpServerTexts.GetDraftDescription,
            McpToolTexts.UntrustedContentNotice,
        ];

        foreach (var text in texts)
        {
            text.ShouldNotContain(RoleWord, Case.Insensitive);
        }
    }

    private static string Visible(string prompt) => InternalWords().Replace(prompt, string.Empty);

    [GeneratedRegex("<internal_words>.*?</internal_words>", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex InternalWords();
}
