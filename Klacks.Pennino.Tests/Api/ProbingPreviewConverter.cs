// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// A preview converter without LibreOffice that records a probe while it converts, i.e. in the middle of a writing round; answers
/// the stub PDF.
/// </summary>
/// <param name="probe">What to record during every conversion</param>
internal sealed class ProbingPreviewConverter(Func<bool> probe) : IPreviewConverter
{
    internal List<bool> Observed { get; } = [];

    public Task<byte[]> ConvertToPdfAsync(byte[] document, string extension, CancellationToken cancellationToken)
    {
        Observed.Add(probe());
        return Task.FromResult(StubPreviewConverter.Pdf);
    }
}
