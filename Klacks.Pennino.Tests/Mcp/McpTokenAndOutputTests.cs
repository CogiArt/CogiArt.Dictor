// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The MCP token string, its state rule and the output caps: a generated token has the prefix, 43 Base64url characters, a matching
/// hash and suffix and no plain key in its string form; the shape check refuses other strings; revocation wins over expiry; a body is
/// cut at a paragraph boundary, never inside a surrogate pair, and a whole result over the limit gets the notice.
/// </summary>
[TestFixture]
public class McpTokenAndOutputTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void A_generated_token_is_well_formed_and_its_string_form_hides_the_key()
    {
        var token = McpTokenGenerator.Generate();

        token.PlainKey.ShouldStartWith(McpDefaults.TokenPrefix);
        token.PlainKey.Length.ShouldBe(McpDefaults.TokenPrefix.Length + 43);
        McpTokenGenerator.IsWellFormed(token.PlainKey).ShouldBeTrue();
        token.Hash.ShouldBe(McpTokenGenerator.Hash(token.PlainKey));
        token.Hash.Length.ShouldBe(64);
        token.DisplaySuffix.ShouldBe(token.PlainKey[^4..]);
        token.ToString().ShouldNotContain(token.PlainKey);
        token.ToString().ShouldNotContain(token.Hash);
        McpTokenGenerator.Generate().PlainKey.ShouldNotBe(token.PlainKey);
    }

    [TestCase("")]
    [TestCase("pennino_mcp_")]
    [TestCase("distill_mcp_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [TestCase("pennino_mcp_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA+")]
    [TestCase("pennino_mcp_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Other_strings_are_not_well_formed(string candidate)
    {
        McpTokenGenerator.IsWellFormed(candidate).ShouldBeFalse();
    }

    [Test]
    public void Revocation_wins_over_expiry_and_the_string_form_names_the_type_only()
    {
        var token = new McpAccessToken { Label = "Claude Code", DisplaySuffix = "abcd", ExpiresUtc = Now };

        token.StateAt(Now.AddSeconds(-1)).ShouldBe(McpTokenState.Active);
        token.StateAt(Now).ShouldBe(McpTokenState.Expired);
        token.RevokedUtc = Now.AddDays(-1);
        token.StateAt(Now.AddDays(-2)).ShouldBe(McpTokenState.Revoked);
        token.ToString().ShouldBe(nameof(McpAccessToken));
    }

    [Test]
    public void A_body_is_cut_at_a_paragraph_boundary()
    {
        var body = "First paragraph.\n\nSecond paragraph that is long.";

        McpResultCap.CutAtParagraph(body, 25, out var truncated).ShouldBe("First paragraph.");
        truncated.ShouldBeTrue();
        McpResultCap.CutAtParagraph(body, 1000, out var whole).ShouldBe(body);
        whole.ShouldBeFalse();
    }

    [Test]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        var text = new string('a', 4) + "😀" + "tail";

        McpResultCap.CutAtParagraph(text, 5, out _).ShouldBe("aaaa");
    }

    [Test]
    public void A_whole_result_over_the_limit_gets_the_notice()
    {
        var cut = McpResultCap.Cut(new string('x', McpDefaults.MaxResultChars + 10));

        cut.ShouldEndWith(McpServerTexts.Truncated);
        cut.Length.ShouldBe(McpDefaults.MaxResultChars + McpServerTexts.Truncated.Length);
        McpResultCap.Cut("short").ShouldBe("short");
    }
}
