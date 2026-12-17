// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Counts failed MCP sign-ins per client key in a fixed window. A failed attempt is answered 401, or 429 once the window is full; while
/// the window is full, <see cref="IsBlocked"/> lets the gate answer 429 before the sign-in, so a flood of bad tokens costs neither a hash
/// nor a database lookup. Pennino listens on this computer only and all local tools share one address, so a full window blocks valid
/// tokens of that address too, until the window ends; locally there is nothing that tells the tools apart before the lookup.
/// </summary>
public interface IMcpUnauthorizedThrottle
{
    /// <summary>
    /// Records one failed sign-in; true when the window of this client was already full, or when the counter already holds the most
    /// addresses it may and this one is new, and the answer is 429 instead of 401.
    /// </summary>
    /// <param name="clientKey">The client's key, or a fixed word when it is unknown</param>
    bool RegisterFailure(string clientKey);

    /// <summary>True while the window of this client is full; records nothing.</summary>
    /// <param name="clientKey">The client's key, or a fixed word when it is unknown</param>
    bool IsBlocked(string clientKey);
}
