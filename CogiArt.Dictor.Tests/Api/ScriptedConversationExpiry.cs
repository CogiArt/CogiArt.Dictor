// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>Knows no retention before the first recorded wait and does its run afterwards.</summary>
/// <param name="clock">Tells how many waits there were</param>
internal sealed class ScriptedConversationExpiry(PauseRecordingClock clock) : IConversationExpiry
{
    public Task<bool> DeleteExpiredAsync(CancellationToken cancellationToken) => Task.FromResult(clock.Count > 0);

    public Task<bool> DeleteIfExpiredAsync(Guid orderId, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<bool> DeleteAsync(Guid orderId, CancellationToken cancellationToken) => Task.FromResult(false);
}
