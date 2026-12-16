// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The outcome of the first-start setup. The string form never prints the session id.
/// </summary>
/// <param name="Result">What happened</param>
/// <param name="SessionToken">The session id for the cookie when the owner was created and signed in; null otherwise</param>
public sealed record SetupOwnerOutcome(SetupOwnerResult Result, string? SessionToken)
{
    public override string ToString() => $"{nameof(SetupOwnerOutcome)} {Result}";
}
