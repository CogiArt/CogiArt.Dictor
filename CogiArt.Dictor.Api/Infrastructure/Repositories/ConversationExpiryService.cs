// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>Deletes expired conversations at the start of the app and then once a day; soon again while the retention is not known.</summary>
public sealed class ConversationExpiryService(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ConversationExpiryService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Daily = TimeSpan.FromDays(1);
    private static readonly TimeSpan RetentionUnknownRetry = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var pause = Daily;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (!await scope.ServiceProvider.GetRequiredService<IConversationExpiry>().DeleteExpiredAsync(stoppingToken))
                {
                    pause = RetentionUnknownRetry;
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Expired conversations could not be deleted ({ExceptionType}).", exception.GetType().Name);
            }

            await Task.Delay(pause, clock, stoppingToken);
        }
    }
}
