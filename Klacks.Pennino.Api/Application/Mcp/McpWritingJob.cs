// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// One writing job of an MCP token: a create or revise round that runs in its own service scope. <see cref="Completion"/> never fails:
/// an unexpected exception ends the job with the code <see cref="McpErrorCodes.Failed"/>. The string form names the type only.
/// </summary>
/// <param name="id">The random job id</param>
/// <param name="tokenId">The token that started it; only that token can read the result</param>
public sealed class McpWritingJob(Guid id, Guid tokenId)
{
    private readonly TaskCompletionSource<Outcome<OrderTurnResponse>> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Guid Id { get; } = id;

    public Guid TokenId { get; } = tokenId;

    public DateTimeOffset? EndedUtc { get; private set; }

    public Task<Outcome<OrderTurnResponse>> Completion => _completion.Task;

    public bool IsRunning => !_completion.Task.IsCompleted;

    /// <param name="outcome">The result of the round</param>
    /// <param name="endedUtc">When the job ended</param>
    public void Finish(Outcome<OrderTurnResponse> outcome, DateTimeOffset endedUtc)
    {
        EndedUtc = endedUtc;
        _completion.TrySetResult(outcome);
    }

    public override string ToString() => nameof(McpWritingJob);
}
