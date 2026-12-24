// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// No Dictor file opens an outbound connection: since the LLM area of CogiArt.Common took over the model settings (submodule
/// 4100ea4, list checked again at a8302b0 and at f8a333f, where the Devices area and the hosting changes G1-G3 added no file that names an
/// HTTP type), Dictor builds no HTTP client of its own; its former model client (<c>Infrastructure/Llm/Providers/</c>,
/// <c>LlmProviderFactory</c>) and its own cloud speech source are gone, and so is the folder allowance <c>Infrastructure/Llm/</c>. Only
/// the files of CogiArt.Common that its README (section 7, "Outbound HTTP: exact files") lists may name an HTTP type, each by its exact
/// path, never by a suffix or a folder: <see cref="LibraryCallers"/> build or send a request (the model clients of the LLM area, the
/// provider discovery and model list, the model sync observer, the answer size cap of the model client, the provider factory that creates the named clients, the cloud speech
/// bridge over the stored keys, and the four speech clients with the Klacks.Stt key handler), <see cref="LibraryTypeNamers"/> only name
/// HTTP types (at 2384c72 also the hosting start check, at ecf1f53 also the throttle counters of the Auth area, which Dictor leaves
/// off, at 8b1dfbf the shared client address key <c>Core/Tokens/KcClientAddress.cs</c> of the MCP and Devices brakes, moved there from
/// <c>Mcp/Auth/McpClientAddress.cs</c>, which now only forwards to it; all three name <c>System.Net.Sockets</c> only for
/// <c>AddressFamily</c> and open no connection, which is why the library README's looser list does not name them). At bae8ae1 the
/// streamed-call idle limit <c>Llm/Clients/LlmStreamDeadline.cs</c> names <c>HttpClient</c> (its timeout) and the library's McpClient
/// area (an app as MCP client of other servers) brings <c>McpClient/Remote/RemoteMcpServerClient.cs</c> as a caller and four files
/// that name HTTP types; Dictor keeps that area off (<c>McpClientAreaOffTests</c>), so these files are compiled in but never
/// registered and never call out; at 90bde5c the area adds <c>McpClient/Remote/McpClientSessionEndHandler.cs</c> (the bounded
/// DELETE that ends a remote MCP session), off and never registered in Dictor like the rest of the area. At 7e96bb5 the
/// files under <c>Core/Outbound/</c> and the two files <c>Llm/Clients/OutboundAddressGuardHandlerFilter.cs</c> and
/// <c>Llm/Clients/OutboundAddressGuardStartCheck.cs</c> belong to the library's opt-in protection against private and internal targets;
/// Dictor does not enable it, and these files only name HTTP and socket types. <c>McpClient/Remote/McpClientCallSendHandler.cs</c> is a
/// <c>DelegatingHandler</c> of the McpClient area, which is off in Dictor and never registered. Model and speech HTTP is allowed: an order goes to the model the owner configured, a recording to the configured
/// recognition, a text to be read to the configured Klacks.Stt, never to a person; Dictor still never sends a message to third
/// parties (<c>NoSendCodeGuardTests</c>). Only the callers may make a call (<c>SendAsync</c>, <c>CreateClient</c>). A new library file
/// that names an HTTP type or makes a call fails here and needs a decision, and the README list with it. At 505f9d7 the linked side of
/// AppLink is on in Dictor: <c>AppLink/Linked/AppLinkSourceClient.cs</c> calls the one source the owner connected (nothing without a
/// link), three further files of that folder only name HTTP types. At bd37d34 the shared sign-in is on:
/// <c>AppLink/SignIn/Linked/SignInSourceClient.cs</c> asks the same source about the sessions opened through it. At
/// a104c33 <c>AppLink/SignIn/Linked/SignInLinkedServiceCollectionExtensions.cs</c> names the HTTP client only to register that of the
/// source for the sign-in-only side, which is off in Dictor. At 5c2e30f <c>AppLink/Linked/AppLinkServerHttpsHandler.cs</c> stands in front
/// of every call to that same source: https only on a server, and a call to a source of this server goes on through a client that dials
/// loopback addresses alone (<c>AppLink/Linked/AppLinkThisMachineDialer.cs</c>, which names sockets for that).
/// </summary>
[TestFixture]
public class OutboundHttpGuardTests
{
    private const string CommonApi = "../common/CogiArt.Common/CogiArt.Common.Api/";

    private static readonly string[] ForbiddenTokens =
        ["HttpClient", "HttpMessageHandler", "WebRequest", "WebClient", "TcpClient", "UdpClient", "System.Net.Sockets", "ClientWebSocket"];

    private static readonly string[] CallTokens = ["SendAsync(", "CreateClient("];

    private static readonly string[] LibraryCallers =
    [
        CommonApi + "AppLink/Linked/AppLinkServerHttpsHandler.cs",
        CommonApi + "AppLink/Linked/AppLinkSourceClient.cs",
        CommonApi + "AppLink/SignIn/Linked/SignInSourceClient.cs",
        CommonApi + "Llm/Clients/Anthropic/AnthropicLlmProviderClient.cs",
        CommonApi + "Llm/Clients/BaseHttpLlmProviderClient.cs",
        CommonApi + "Llm/Clients/DeepSeekLlmProviderClient.cs",
        CommonApi + "Llm/Clients/Gemini/GeminiLlmProviderClient.cs",
        CommonApi + "Llm/Clients/GenericOpenAiCompatibleLlmProviderClient.cs",
        CommonApi + "Llm/Clients/MistralLlmProviderClient.cs",
        CommonApi + "Llm/Clients/OpenAiCompatibleLlmProviderClient.cs",
        CommonApi + "Llm/Clients/OpenAiLlmProviderClient.cs",
        CommonApi + "Llm/Clients/ResponseObservingHandler.cs",
        CommonApi + "Llm/Clients/ResponseSizeCapHandler.cs",
        CommonApi + "Llm/Discovery/ConnectivityProbeLlmProviderClient.cs",
        CommonApi + "Llm/Providers/LlmProviderFactory.cs",
        CommonApi + "Llm/Sync/ModelEndpointLlmProviderClient.cs",
        CommonApi + "LlmSpeech/StoredKeyCloudSpeechProviderClient.cs",
        CommonApi + "McpClient/Remote/McpClientCallSendHandler.cs",
        CommonApi + "McpClient/Remote/McpClientSessionEndHandler.cs",
        CommonApi + "McpClient/Remote/RemoteMcpServerClient.cs",
        CommonApi + "Speech/Cleanup/LocalCleanupClient.cs",
        CommonApi + "Speech/Cloud/CloudSttClient.cs",
        CommonApi + "Speech/Stt/LocalSttApiKeyHandler.cs",
        CommonApi + "Speech/Stt/LocalSttClient.cs",
        CommonApi + "Speech/Synthesis/LocalTtsClient.cs",
    ];

    private static readonly string[] LibraryTypeNamers =
    [
        CommonApi + "AppLink/Linked/AppLinkHttpClientNames.cs",
        CommonApi + "AppLink/Linked/AppLinkHttpClientSetup.cs",
        CommonApi + "AppLink/Linked/AppLinkLinkedServiceCollectionExtensions.cs",
        CommonApi + "AppLink/Linked/AppLinkThisMachineDialer.cs",
        CommonApi + "AppLink/SignIn/Linked/SignInLinkedServiceCollectionExtensions.cs",
        CommonApi + "Auth/Throttle/AuthThrottleCounters.cs",
        CommonApi + "Core/Http/CappedContentReader.cs",
        CommonApi + "Core/Outbound/KcAddressRanges.cs",
        CommonApi + "Core/Outbound/KcCheckedConnector.cs",
        CommonApi + "Core/Outbound/KcOutboundAddressGuard.cs",
        CommonApi + "Core/Outbound/KcOutboundAddressGuardOptions.cs",
        CommonApi + "Core/Outbound/KcOutboundAddressRule.cs",
        CommonApi + "Core/Tokens/KcClientAddress.cs",
        CommonApi + "Hosting/KcHostingConfigurationCheck.cs",
        CommonApi + "Llm/Clients/ILlmHttpClientCustomizer.cs",
        CommonApi + "Llm/Clients/LlmHttpClientLimits.cs",
        CommonApi + "Llm/Clients/LlmHttpClientNames.cs",
        CommonApi + "Llm/Clients/LlmHttpClientSetup.cs",
        CommonApi + "Llm/Clients/LlmStreamDeadline.cs",
        CommonApi + "Llm/Clients/NoLlmHttpClientCustomizer.cs",
        CommonApi + "Llm/Clients/OutboundAddressGuardHandlerFilter.cs",
        CommonApi + "Llm/Clients/OutboundAddressGuardStartCheck.cs",
        CommonApi + "Llm/LlmServiceCollectionExtensions.cs",
        CommonApi + "McpClient/Address/McpClientConnectRule.cs",
        CommonApi + "McpClient/McpClientServiceCollectionExtensions.cs",
        CommonApi + "McpClient/Remote/McpClientHttpClientNames.cs",
        CommonApi + "McpClient/Remote/McpClientHttpClientSetup.cs",
        CommonApi + "Speech/Cleanup/LocalCleanupContract.cs",
        CommonApi + "Speech/Cleanup/LocalCleanupHttpClientSetup.cs",
        CommonApi + "Speech/Cloud/ICloudSpeechProviderSource.cs",
        CommonApi + "Speech/Cloud/NoCloudSpeechProviders.cs",
        CommonApi + "Speech/SpeechServiceCollectionExtensions.cs",
        CommonApi + "Speech/Stt/LocalSttContract.cs",
        CommonApi + "Speech/Stt/LocalSttHttpClientSetup.cs",
        CommonApi + "Speech/Stt/SpeechAnswerReader.cs",
    ];

    [Test]
    public void No_api_file_outside_the_listed_library_files_names_an_outbound_connection()
    {
        SourceTokenScan.ScanApi(ForbiddenTokens, [.. LibraryCallers, .. LibraryTypeNamers]).ShouldBeEmpty();
    }

    [Test]
    public void Only_the_listed_library_callers_make_a_call()
    {
        SourceTokenScan.ScanApi(CallTokens, LibraryCallers).ShouldBeEmpty();
    }

    [Test]
    public void The_listed_library_files_exist()
    {
        foreach (var file in LibraryCallers.Concat(LibraryTypeNamers))
        {
            File.Exists(Path.Combine(RepositoryPaths.ApiRoot(), file)).ShouldBeTrue(file);
        }
    }

    [TestCase("services.AddHttpClient();", "HttpClient")]
    [TestCase("using var client = new HttpClient();", "HttpClient")]
    [TestCase("var socket = new TcpClient();", "TcpClient")]
    public void The_guard_detects_an_outbound_client_in_a_dictor_file(string source, string expected)
    {
        SourceTokenScan.Find(source, "Application/Services/Other.cs", ForbiddenTokens, [.. LibraryCallers, .. LibraryTypeNamers]).ShouldContain(expected);
    }

    [Test]
    public void Dictor_llm_code_may_no_longer_use_an_http_client()
    {
        SourceTokenScan.Find("new HttpClient()", "Infrastructure/Llm/LlmOrderPlanner.cs", ForbiddenTokens, [.. LibraryCallers, .. LibraryTypeNamers])
            .ShouldContain("HttpClient");
    }

    [Test]
    public void The_guard_detects_a_new_library_file_with_an_http_client_or_a_call()
    {
        SourceTokenScan.Find("new HttpClient()", CommonApi + "Llm/Clients/OtherLlmProviderClient.cs", ForbiddenTokens, [.. LibraryCallers, .. LibraryTypeNamers])
            .ShouldContain("HttpClient");
        SourceTokenScan.Find("await base.SendAsync(request, token);", CommonApi + "Llm/Clients/LlmHttpClientSetup.cs", CallTokens, LibraryCallers)
            .ShouldContain("SendAsync(");
    }

    [Test]
    public void A_listed_file_is_matched_exactly_not_as_a_prefix()
    {
        SourceTokenScan.Find("new HttpClient()", CommonApi + "Llm/Clients/OpenAiLlmProviderClient.cs.bak/Other.cs", ForbiddenTokens, LibraryCallers)
            .ShouldContain("HttpClient");
    }
}
