// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The writing budget of the MCP tokens, in memory: each token may start <see cref="McpWritingLimits.CallsPerWindow"/> writing jobs in
/// any sliding window of <see cref="McpWritingLimits.BudgetWindow"/>. A start is charged when it is made, also when the job later fails,
/// because the model call may already have cost money. Registered as a singleton; a restart clears it.
/// </summary>
/// <param name="limits">The budget per window</param>
/// <param name="time">Current time</param>
public sealed class McpWriteBudget(McpWritingLimits limits, TimeProvider time)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _starts = [];

    /// <summary>Charges one writing call to the token; false (and nothing charged) when its budget of the window is used up.</summary>
    /// <param name="tokenId">The calling token</param>
    public bool TryCharge(Guid tokenId)
    {
        lock (_gate)
        {
            var now = time.GetUtcNow();
            if (!_starts.TryGetValue(tokenId, out var starts))
            {
                starts = new Queue<DateTimeOffset>();
                _starts[tokenId] = starts;
            }

            while (starts.Count > 0 && now - starts.Peek() >= limits.BudgetWindow)
            {
                starts.Dequeue();
            }

            if (starts.Count >= limits.CallsPerWindow)
            {
                return false;
            }

            starts.Enqueue(now);
            return true;
        }
    }
}
