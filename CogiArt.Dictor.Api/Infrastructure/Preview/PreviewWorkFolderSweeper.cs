// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Preview;

/// <summary>
/// Sweeps the leftover preview work folders (<see cref="PreviewWorkFolders.SweepStale"/>) once at the start and then every
/// <see cref="Interval"/>, so a folder a cancelled or crashed conversion left behind does not stay.
/// </summary>
/// <param name="folders">The preview work folders</param>
/// <param name="timeProvider">The clock of the timer</param>
/// <param name="logger">Records a failed sweep and how many folders a sweep removed</param>
public sealed class PreviewWorkFolderSweeper(PreviewWorkFolders folders, TimeProvider timeProvider, ILogger<PreviewWorkFolderSweeper> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            Sweep();
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private void Sweep()
    {
        try
        {
            var deleted = folders.SweepStale();
            if (deleted > 0)
            {
                logger.LogInformation("Removed {Count} leftover preview work folders.", deleted);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "The preview work folders could not be swept.");
        }
    }
}
