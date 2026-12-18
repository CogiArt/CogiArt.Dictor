// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;
using Klacks.Common.Api.Mcp.Jobs;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The last writing job each token started, so a busy refusal can name the job the token is still running (the library's job start
/// says only that the token is busy). The registry stays the judge: a remembered job counts only while the registry still finds it
/// running for that token. A singleton in memory; a restart forgets it together with the jobs.
/// </summary>
/// <param name="registry">The library's job registry</param>
public sealed class McpRunningJobs(McpJobRegistry registry)
{
    private readonly ConcurrentDictionary<Guid, Guid> _lastJob = new();

    /// <param name="tokenId">The token that started the job</param>
    /// <param name="jobId">The started job</param>
    public void Remember(Guid tokenId, Guid jobId) => _lastJob[tokenId] = jobId;

    /// <summary>The job of the token that is still running; null when none is known.</summary>
    /// <param name="tokenId">The busy token</param>
    public Guid? RunningOf(Guid tokenId) =>
        _lastJob.TryGetValue(tokenId, out var jobId) && registry.Find(jobId, tokenId) is { State: McpJobState.Running } ? jobId : null;
}
