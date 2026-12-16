// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// An HTTP handler without network: records the request (with its body) and answers the given status and JSON, or throws.
/// </summary>
/// <param name="status">The status to answer</param>
/// <param name="json">The body to answer</param>
/// <param name="failure">An exception to throw instead of answering</param>
internal sealed class RecordingHttpHandler(HttpStatusCode status, string json, Exception? failure = null) : HttpMessageHandler
{
    internal HttpRequestMessage? Request { get; private set; }

    internal string? Body { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Request = request;
        Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        if (failure is not null)
        {
            throw failure;
        }

        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
