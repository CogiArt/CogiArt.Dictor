// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

/// <summary>
/// The sign-in brake: four free failures, then 1 s doubling up to 60 s, cleared by a success.
/// </summary>
[TestFixture]
public class LoginBrakeTests
{
    [Test]
    public void The_first_four_failures_are_free_then_the_lock_doubles_up_to_sixty_seconds()
    {
        var clock = new ManualClock();
        var brake = new LoginBrake(clock);
        var locks = new List<double>();
        for (var failure = 0; failure < 12; failure++)
        {
            locks.Add(brake.CountFailure()?.TotalSeconds ?? 0);
        }

        locks.ShouldBe([0, 0, 0, 0, 1, 2, 4, 8, 16, 32, 60, 60]);
    }

    [Test]
    public void The_lock_runs_out_with_the_clock_and_a_success_clears_the_count()
    {
        var clock = new ManualClock();
        var brake = new LoginBrake(clock);
        for (var failure = 0; failure < 6; failure++)
        {
            brake.CountFailure();
        }

        brake.RemainingLock().ShouldBe(TimeSpan.FromSeconds(2));
        clock.Advance(TimeSpan.FromSeconds(2));
        brake.RemainingLock().ShouldBeNull();

        brake.Clear();

        brake.CountFailure().ShouldBeNull();
        brake.RemainingLock().ShouldBeNull();
    }
}
