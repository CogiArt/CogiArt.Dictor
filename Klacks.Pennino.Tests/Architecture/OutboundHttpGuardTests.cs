// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// Only the LLM code (<c>Infrastructure/Llm/</c>, including Pennino's speech ports there) and the speech code of Klacks.Common may open
/// an outbound connection; no other API file names an HTTP client or a socket. Klacks.Common S1 + S2 (pinned 2026-12-17, 024cf73) calls
/// out from exactly four classes, as its README lists them: <c>LocalSttClient</c> (the configured Klacks.Stt: health, model list,
/// transcription), <c>CloudSttClient</c> (only through the client Pennino's <c>PenninoCloudSpeechProviders</c> hands over; it names no
/// HTTP type, so the call check below covers it), <c>LocalCleanupClient</c> (the configured local cleanup service) and
/// <c>LocalTtsClient</c> (the voice: synthesis and the voice check, on the same configured Klacks.Stt). Speech and model HTTP is
/// allowed: a recording goes to the configured recognition, a transcript to the configured model, a text to be read to the configured
/// Klacks.Stt, never to a person; Pennino still never sends a message to third parties (<c>NoSendCodeGuardTests</c>). The other
/// allow-listed library files only name the type: the two named client registrations (no redirect, no proxy), their name constants,
/// the port interface and its empty default, and the registration that calls the two setups. <c>LocalSttApiKeyHandler</c> passes the
/// Klacks.Stt calls on with the bearer key (<c>base.SendAsync</c>) and is allowed in the call check only. The README's other files that
/// only name HTTP types (<c>CappedContentReader</c>, <c>SpeechAnswerReader</c>) contain none of the tokens checked here and need no
/// entry. A new library file that names an HTTP type, or a call (<c>SendAsync</c>, <c>CreateClient</c>) outside the four callers,
/// fails here and needs a decision.
/// </summary>
[TestFixture]
public class OutboundHttpGuardTests
{
    internal const string LlmFolder = "Infrastructure/Llm/";
    private const string CommonSpeech = "../common/Klacks.Common/Klacks.Common.Api/Speech/";
    private const string LocalSttClientFile = CommonSpeech + "Stt/LocalSttClient.cs";
    private const string CloudSttClientFile = CommonSpeech + "Cloud/CloudSttClient.cs";
    private const string LocalCleanupClientFile = CommonSpeech + "Cleanup/LocalCleanupClient.cs";
    private const string LocalTtsClientFile = CommonSpeech + "Synthesis/LocalTtsClient.cs";
    private const string LocalSttKeyHandlerFile = CommonSpeech + "Stt/LocalSttApiKeyHandler.cs";

    private static readonly string[] ForbiddenTokens =
        ["HttpClient", "HttpMessageHandler", "WebRequest", "WebClient", "TcpClient", "UdpClient", "System.Net.Sockets", "ClientWebSocket"];

    private static readonly string[] CallTokens = ["SendAsync(", "CreateClient("];

    private static readonly string[] CommonSpeechCallers = [LocalSttClientFile, CloudSttClientFile, LocalCleanupClientFile, LocalTtsClientFile];

    private static readonly string[] CommonSpeechWiring =
    [
        CommonSpeech + "Stt/LocalSttHttpClientSetup.cs",
        CommonSpeech + "Stt/LocalSttContract.cs",
        CommonSpeech + "Cleanup/LocalCleanupHttpClientSetup.cs",
        CommonSpeech + "Cleanup/LocalCleanupContract.cs",
        CommonSpeech + "Cloud/ICloudSpeechProviderSource.cs",
        CommonSpeech + "Cloud/NoCloudSpeechProviders.cs",
        CommonSpeech + "SpeechServiceCollectionExtensions.cs",
    ];

    [Test]
    public void No_api_file_outside_the_llm_code_and_the_speech_clients_opens_an_outbound_connection()
    {
        SourceTokenScan.ScanApi(ForbiddenTokens, [LlmFolder, .. CommonSpeechCallers, .. CommonSpeechWiring]).ShouldBeEmpty();
    }

    [Test]
    public void Only_the_four_speech_clients_of_klacks_common_make_a_call()
    {
        var offenders = RepositoryPaths.ApiSourceFiles()
            .Select(path => (Path: RepositoryPaths.Relative(path), Source: File.ReadAllText(path)))
            .Where(file => file.Path.StartsWith(CommonSpeech, StringComparison.Ordinal))
            .SelectMany(file => SourceTokenScan.Find(file.Source, file.Path, CallTokens, [.. CommonSpeechCallers, LocalSttKeyHandlerFile]).Select(token => $"{file.Path}: {token}"))
            .ToList();

        offenders.ShouldBeEmpty();
    }

    [Test]
    public void The_allow_listed_library_files_exist()
    {
        foreach (var file in CommonSpeechCallers.Concat(CommonSpeechWiring).Append(LocalSttKeyHandlerFile))
        {
            File.Exists(Path.Combine(RepositoryPaths.ApiRoot(), file)).ShouldBeTrue(file);
        }
    }

    [TestCase("services.AddHttpClient();", "HttpClient")]
    [TestCase("using var client = new HttpClient();", "HttpClient")]
    [TestCase("var socket = new TcpClient();", "TcpClient")]
    public void The_guard_detects_an_outbound_client_outside_the_llm_code(string source, string expected)
    {
        SourceTokenScan.Find(source, "Application/Services/Other.cs", ForbiddenTokens, [LlmFolder]).ShouldContain(expected);
    }

    [Test]
    public void The_guard_detects_a_new_library_file_with_an_http_client()
    {
        SourceTokenScan.Find("new HttpClient()", CommonSpeech + "Stt/OtherClient.cs", ForbiddenTokens, [.. CommonSpeechCallers, .. CommonSpeechWiring])
            .ShouldContain("HttpClient");
    }

    [Test]
    public void The_llm_code_may_use_an_http_client()
    {
        SourceTokenScan.Find("new HttpClient()", LlmFolder + "LlmComposer.cs", ForbiddenTokens, [LlmFolder]).ShouldBeEmpty();
    }
}
