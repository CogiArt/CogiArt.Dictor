// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Tests.Application;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The brake of failed MCP sign-ins: a client is blocked only once its window holds the full number of failures, a look at the block
/// records nothing, another client is not blocked, and the block ends with the window.
/// </summary>
[TestFixture]
public class McpUnauthorizedThrottleTests
{
    private const string Client = "127.0.0.1";
    private const string OtherClient = "127.0.0.2";

    [Test]
    public void A_client_is_blocked_from_the_full_window_until_it_ends()
    {
        var clock = new ManualClock();
        var throttle = new McpUnauthorizedThrottle(clock);

        for (var failure = 0; failure < McpDefaults.UnauthorizedFailuresPerWindow; failure++)
        {
            throttle.IsBlocked(Client).ShouldBeFalse();
            throttle.RegisterFailure(Client).ShouldBeFalse();
        }

        throttle.IsBlocked(Client).ShouldBeTrue();
        throttle.IsBlocked(OtherClient).ShouldBeFalse();
        throttle.RegisterFailure(Client).ShouldBeTrue();
        clock.Advance(TimeSpan.FromSeconds(McpDefaults.UnauthorizedWindowSeconds));
        throttle.IsBlocked(Client).ShouldBeFalse();
    }
}
