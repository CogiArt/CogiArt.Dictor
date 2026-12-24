// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using CogiArt.Dictor.Api.Presentation.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// On a server <c>/mcp</c> answers only a program of the same server, and only when the installation allows it: the request has to come
/// over the proxy's socket with a loopback client address. Every other request gets 404 before the sign-in.
/// </summary>
[TestFixture]
public class McpSameMachineTests
{
    [TestCase("/mcp", "127.0.0.1", true, true, true)]
    [TestCase("/MCP/", "::1", true, true, true)]
    [TestCase("//mcp", "::ffff:127.0.0.1", true, true, true)]
    [TestCase("/mcp", "127.0.0.1", true, false, false)]
    [TestCase("/mcp", "127.0.0.1", false, true, false)]
    [TestCase("/mcp", "203.0.113.5", true, true, false)]
    [TestCase("/mcp", "10.0.0.5", true, true, false)]
    [TestCase("/mcp", null, true, true, false)]
    [TestCase("//MCP//x", "203.0.113.5", true, true, false)]
    public async Task The_gate_admits_only_this_server(string path, string? client, bool overSocket, bool allowed, bool passes)
    {
        var (context, passed) = Request(path, client, overSocket);

        await new McpSameMachineGate(passed.Next, Configuration(allowed)).InvokeAsync(context);

        passed.Count.ShouldBe(passes ? 1 : 0);
        context.Response.StatusCode.ShouldBe(passes ? StatusCodes.Status200OK : StatusCodes.Status404NotFound);
    }

    [TestCase("/api/session")]
    [TestCase("/mcpx")]
    [TestCase("/")]
    public async Task Other_paths_are_not_its_business(string path)
    {
        var (context, passed) = Request(path, "203.0.113.5", false);

        await new McpSameMachineGate(passed.Next, Configuration(false)).InvokeAsync(context);

        passed.Count.ShouldBe(1);
    }

    private static (DefaultHttpContext Context, Passed Passed) Request(string path, string? client, bool overSocket)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Connection.RemoteIpAddress = client is null ? null : IPAddress.Parse(client);
        if (overSocket)
        {
            context.Features.Set(ProxySocketConnection.Instance);
        }

        return (context, new Passed());
    }

    private static IConfiguration Configuration(bool allowed) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [McpSameMachineGate.AllowKey] = allowed ? "true" : null })
            .Build();

    private sealed class Passed
    {
        public int Count { get; private set; }

        public Task Next(HttpContext context)
        {
            Count++;
            return Task.CompletedTask;
        }
    }
}
