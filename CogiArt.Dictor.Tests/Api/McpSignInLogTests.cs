// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Bad tokens do not grow the log: the framework base of the token sign-in logs every failed sign-in and every challenge at Information
/// under the handler's type name (shown by the control run with that category opened to Trace), and the MCP area of CogiArt.Common
/// raises that category to Warning, so the same requests leave no entry of it on Dictor's host.
/// </summary>
[TestFixture]
public class McpSignInLogTests
{
    private const int BadRequests = 5;

    private static readonly string HandlerCategory = typeof(McpTokenAuthenticationHandler).FullName!;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [Test]
    public async Task Bad_tokens_leave_no_entry_of_the_sign_in()
    {
        var entries = await SendBadTokensAsync(openCategory: false);

        entries.Where(entry => entry.Category == HandlerCategory).ShouldBeEmpty();
    }

    [Test]
    public async Task Without_the_filter_the_framework_base_would_log_each_bad_token()
    {
        var entries = await SendBadTokensAsync(openCategory: true);

        entries.Count(entry => entry.Category == HandlerCategory && entry.Level == LogLevel.Information).ShouldBeGreaterThanOrEqualTo(BadRequests);
    }

    private static async Task<IReadOnlyList<(string Category, LogLevel Level)>> SendBadTokensAsync(bool openCategory)
    {
        var capture = new CapturingLogger();
        using var factory = new DictorApiFactory(services: services =>
        {
            services.AddSingleton<ILoggerProvider>(capture);
            if (openCategory)
            {
                services.AddLogging(logging => logging.AddFilter(HandlerCategory, LogLevel.Trace));
            }
        });
        using var tool = factory.CreateClient();
        var unknown = McpDefaults.TokenPrefix + new string('B', 43);

        for (var attempt = 0; attempt < BadRequests; attempt++)
        {
            (await tool.SendAsync(McpApi.RawPost(unknown, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        return capture.Entries;
    }
}
