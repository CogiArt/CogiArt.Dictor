// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace CogiArt.Dictor.Tests.Scripts;

/// <summary>
/// A speech service on a free loopback port that only notes what it is asked: it lists <see cref="Installed"/> at
/// <c>v1/models</c> (or answers 503 there while <see cref="Listing"/> is off) and answers every installation with 201 without
/// loading anything.
/// </summary>
internal sealed class FakeSpeechService : IDisposable
{
    private const string ModelsPath = "/v1/models";
    private const string InstallPrefix = ModelsPath + "/";

    private readonly HttpListener _listener = new();
    private readonly ConcurrentQueue<string> _installs = new();

    internal FakeSpeechService(params string[] installed)
    {
        Installed = installed;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/";
        }

        _listener.Prefixes.Add(Url);
        _listener.Start();
        _ = Task.Run(ServeAsync);
    }

    internal string Url { get; }

    internal string[] Installed { get; }

    internal bool Listing { get; init; } = true;

    /// <summary>The ids an installation was asked for, in order.</summary>
    internal IReadOnlyList<string> Installs => [.. _installs];

    public void Dispose() => _listener.Close();

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            var path = context.Request.Url!.AbsolutePath;
            if (context.Request.HttpMethod == "POST" && path.StartsWith(InstallPrefix, StringComparison.Ordinal))
            {
                _installs.Enqueue(path[InstallPrefix.Length..]);
                context.Response.StatusCode = (int)HttpStatusCode.Created;
            }
            else if (path == ModelsPath && Listing)
            {
                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { data = Installed.Select(id => new { id }) }));
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(body);
            }
            else
            {
                context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
            }

            context.Response.Close();
        }
    }
}
