// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A preview converter that never finishes until its call is cancelled, to cancel a round while the document file is already stored.
/// </summary>
internal sealed class HangingPreviewConverter : IPreviewConverter
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Task Started => _started.Task;

    public async Task<byte[]> ConvertToPdfAsync(byte[] document, string extension, CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return [];
    }
}
