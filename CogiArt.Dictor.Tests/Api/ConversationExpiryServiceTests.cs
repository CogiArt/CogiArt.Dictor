// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>How long the expiry service waits after a run.</summary>
[TestFixture]
public class ConversationExpiryServiceTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Test]
    public async Task An_unknown_retention_is_tried_again_after_a_minute_and_a_done_run_after_a_day()
    {
        var clock = new PauseRecordingClock(pauses: 2);
        await using var services = new ServiceCollection()
            .AddScoped<IConversationExpiry>(_ => new ScriptedConversationExpiry(clock))
            .BuildServiceProvider();
        using var service = new ConversationExpiryService(
            services.GetRequiredService<IServiceScopeFactory>(), clock, NullLogger<ConversationExpiryService>.Instance);

        await service.StartAsync(CancellationToken.None);
        var pauses = await clock.Recorded.WaitAsync(Patience);
        await service.StopAsync(CancellationToken.None);

        pauses.ShouldBe([TimeSpan.FromMinutes(1), TimeSpan.FromDays(1)]);
    }
}
