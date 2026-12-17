// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The writing jobs of the MCP tools, in memory. A job runs a create or revise round through a <see cref="McpDraftGateway"/> of its own
/// service scope on a background task with a cancellation of its own (linked to the application's shutdown), so a client that hangs up
/// does not cancel a paid model call, but a revocation of the token does (<see cref="CancelFor"/>). A token may run
/// <see cref="McpWritingLimits.JobsPerToken"/> job and the process <see cref="McpWritingLimits.JobsPerProcess"/> jobs at a time (busy),
/// and each start is charged to the token's <see cref="McpWriteBudget"/> (writeLimit). A finished job stays readable for
/// <see cref="McpWritingLimits.Retention"/>, only by the token that started it; at most <see cref="McpDefaults.MaxRetainedJobs"/> are kept
/// (the oldest finished ones go first). A restart loses every job; a finished create has stored its order anyway. Nothing of a job's
/// text is logged, an unexpected failure only by its exception type.
/// </summary>
/// <param name="scopes">Makes the service scope of a job</param>
/// <param name="budget">The writing budget of the tokens</param>
/// <param name="limits">Wait, retention and the job limits</param>
/// <param name="time">Current time</param>
/// <param name="lifetime">Its stopping token cancels running jobs</param>
/// <param name="logger">Receives the exception type of a failed job</param>
public sealed class McpWritingJobs(
    IServiceScopeFactory scopes,
    McpWriteBudget budget,
    McpWritingLimits limits,
    TimeProvider time,
    IHostApplicationLifetime lifetime,
    ILogger<McpWritingJobs> logger)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, McpWritingJob> _jobs = [];

    /// <param name="tokenId">The calling token</param>
    /// <param name="work">The round to run with the gateway of the job's own scope</param>
    public McpJobStart TryStart(
        Guid tokenId, Func<McpDraftGateway, CancellationToken, Task<Outcome<OrderTurnResponse>>> work)
    {
        McpWritingJob job;
        lock (_gate)
        {
            Prune();
            var running = _jobs.Values.Where(candidate => candidate.IsRunning).ToList();
            var own = running.Where(candidate => candidate.TokenId == tokenId).ToList();
            if (own.Count >= limits.JobsPerToken)
            {
                return new McpJobStart(null, McpErrorCodes.Busy, own[0].Id);
            }

            if (running.Count >= limits.JobsPerProcess)
            {
                return new McpJobStart(null, McpErrorCodes.Busy, null);
            }

            if (!budget.TryCharge(tokenId))
            {
                return new McpJobStart(null, McpErrorCodes.WriteLimit, null);
            }

            job = new McpWritingJob(Guid.NewGuid(), tokenId, lifetime.ApplicationStopping);
            _jobs[job.Id] = job;
        }

        _ = Task.Run(() => RunAsync(job, work));
        return new McpJobStart(job, null, null);
    }

    /// <summary>The job with this id when the token started it and it is still kept; null otherwise.</summary>
    /// <param name="tokenId">The calling token</param>
    /// <param name="jobId">The job id the tool sent</param>
    public McpWritingJob? Find(Guid tokenId, Guid jobId)
    {
        lock (_gate)
        {
            Prune();
            return _jobs.TryGetValue(jobId, out var job) && job.TokenId == tokenId ? job : null;
        }
    }

    /// <summary>
    /// Cancels every running job of the token, called after its revocation is stored: the round stops at its next cancellation point
    /// and nothing of it is saved.
    /// </summary>
    /// <param name="tokenId">The revoked token</param>
    public void CancelFor(Guid tokenId)
    {
        List<McpWritingJob> running;
        lock (_gate)
        {
            running = _jobs.Values.Where(job => job.TokenId == tokenId && job.IsRunning).ToList();
        }

        foreach (var job in running)
        {
            job.Cancel();
        }
    }

    /// <summary>Waits up to <see cref="McpWritingLimits.Wait"/> for the job; true when it has finished.</summary>
    /// <param name="job">The job</param>
    /// <param name="cancellationToken">Ends the wait (not the job) when the caller gives up</param>
    public async Task<bool> WaitAsync(McpWritingJob job, CancellationToken cancellationToken)
    {
        await Task.WhenAny(job.Completion, Task.Delay(limits.Wait, time, cancellationToken)).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return job.Completion.IsCompleted;
    }

    private async Task RunAsync(McpWritingJob job, Func<McpDraftGateway, CancellationToken, Task<Outcome<OrderTurnResponse>>> work)
    {
        Outcome<OrderTurnResponse> outcome;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            outcome = await work(scope.ServiceProvider.GetRequiredService<McpDraftGateway>(), job.CancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning("An MCP writing job failed ({ExceptionType})", exception.GetType().Name);
            outcome = Outcome<OrderTurnResponse>.Fail(McpErrorCodes.Failed);
        }

        job.Finish(outcome, time.GetUtcNow());
    }

    private void Prune()
    {
        var now = time.GetUtcNow();
        foreach (var id in _jobs.Values.Where(job => job.EndedUtc is { } ended && now - ended >= limits.Retention).Select(job => job.Id).ToList())
        {
            _jobs.Remove(id);
        }

        var excess = _jobs.Count - McpDefaults.MaxRetainedJobs;
        if (excess < 0)
        {
            return;
        }

        foreach (var id in _jobs.Values.Where(job => !job.IsRunning).OrderBy(job => job.EndedUtc).Take(excess + 1).Select(job => job.Id).ToList())
        {
            _jobs.Remove(id);
        }
    }
}
