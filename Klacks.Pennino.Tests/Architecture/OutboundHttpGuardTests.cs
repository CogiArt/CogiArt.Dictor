// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Only the LLM code (<c>Infrastructure/Llm/</c>) may open an outbound connection; no other API file names an HTTP client or a socket.
/// </summary>
[TestFixture]
public class OutboundHttpGuardTests
{
    internal const string LlmFolder = "Infrastructure/Llm/";

    private static readonly string[] ForbiddenTokens =
        ["HttpClient", "HttpMessageHandler", "WebRequest", "WebClient", "TcpClient", "UdpClient", "System.Net.Sockets", "ClientWebSocket"];

    [Test]
    public void No_api_file_outside_the_llm_code_opens_an_outbound_connection()
    {
        SourceTokenScan.ScanApi(ForbiddenTokens, [LlmFolder]).ShouldBeEmpty();
    }

    [TestCase("services.AddHttpClient();", "HttpClient")]
    [TestCase("using var client = new HttpClient();", "HttpClient")]
    [TestCase("var socket = new TcpClient();", "TcpClient")]
    public void The_guard_detects_an_outbound_client_outside_the_llm_code(string source, string expected)
    {
        SourceTokenScan.Find(source, "Application/Services/Other.cs", ForbiddenTokens, [LlmFolder]).ShouldContain(expected);
    }

    [Test]
    public void The_llm_code_may_use_an_http_client()
    {
        SourceTokenScan.Find("new HttpClient()", LlmFolder + "LlmComposer.cs", ForbiddenTokens, [LlmFolder]).ShouldBeEmpty();
    }
}
