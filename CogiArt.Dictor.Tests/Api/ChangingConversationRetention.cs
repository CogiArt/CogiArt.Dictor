// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>A retention that changes after the first fresh question, as between listing and deleting.</summary>
/// <param name="first">The days of the first answer</param>
/// <param name="later">The days of every later answer; null stands for a value that is not known</param>
internal sealed class ChangingConversationRetention(int first, int? later) : IConversationRetention
{
    public int FreshAsks { get; private set; }

    public int? Days => FreshAsks <= 1 ? first : later;

    public DateTime? ExpiredAtOrBefore(DateTime nowUtc) => Days is { } days ? nowUtc.AddDays(-days) : null;

    public Task<DateTime?> ExpiredAtOrBeforeFreshAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        FreshAsks++;
        return Task.FromResult(ExpiredAtOrBefore(nowUtc));
    }
}
