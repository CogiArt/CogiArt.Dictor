// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// One writing job of an MCP token: a create or revise round that runs in its own service scope. <see cref="Completion"/> never fails:
/// an unexpected exception or a cancellation ends the job with the code <see cref="McpErrorCodes.Failed"/>. The job owns its
/// cancellation source, linked to the application's shutdown; <see cref="Cancel"/> stops the round, for example when its token is
/// revoked. The source is disposed when the job ends. The string form names the type only.
/// </summary>
/// <param name="id">The random job id</param>
/// <param name="tokenId">The token that started it; only that token can read the result</param>
/// <param name="stopping">The application's shutdown, linked into the job's own cancellation</param>
public sealed class McpWritingJob(Guid id, Guid tokenId, CancellationToken stopping)
{
    private readonly TaskCompletionSource<Outcome<OrderTurnResponse>> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _cancellation = CancellationTokenSource.CreateLinkedTokenSource(stopping);
    private readonly Lock _gate = new();
    private bool _ended;

    public Guid Id { get; } = id;

    public Guid TokenId { get; } = tokenId;

    public DateTimeOffset? EndedUtc { get; private set; }

    public Task<Outcome<OrderTurnResponse>> Completion => _completion.Task;

    public bool IsRunning => !_completion.Task.IsCompleted;

    public CancellationToken CancellationToken => _cancellation.Token;

    /// <summary>Cancels the round; does nothing once the job has ended.</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            if (!_ended)
            {
                _cancellation.Cancel();
            }
        }
    }

    /// <param name="outcome">The result of the round</param>
    /// <param name="endedUtc">When the job ended</param>
    public void Finish(Outcome<OrderTurnResponse> outcome, DateTimeOffset endedUtc)
    {
        lock (_gate)
        {
            _ended = true;
            _cancellation.Dispose();
        }

        EndedUtc = endedUtc;
        _completion.TrySetResult(outcome);
    }

    public override string ToString() => nameof(McpWritingJob);
}
