// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The outcome of a sign-in. The string form never prints the session id.
/// </summary>
/// <param name="Result">What happened</param>
/// <param name="SessionToken">The session id for the cookie after a successful sign-in; null otherwise</param>
/// <param name="RetryAfter">How long the sign-in brake still locks, when <paramref name="Result"/> is Braked; null otherwise</param>
public sealed record OwnerLoginOutcome(OwnerLoginResult Result, string? SessionToken, TimeSpan? RetryAfter = null)
{
    public override string ToString() => $"{nameof(OwnerLoginOutcome)} {Result}";
}
