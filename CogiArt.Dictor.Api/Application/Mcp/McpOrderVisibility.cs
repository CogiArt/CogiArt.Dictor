// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// Which orders a token may list, read and revise, from its scope: exactly <see cref="McpScopes.AllOrders"/> sees every order, every
/// other scope (the default <see cref="McpScopes.OwnOrders"/>, and fail closed a missing or unknown one) only the orders started with
/// this token.
/// </summary>
public static class McpOrderVisibility
{
    /// <summary>The token id to filter orders by, or null when the token sees all orders.</summary>
    /// <param name="caller">The signed-in token</param>
    public static Guid? CreatedViaFilter(McpCaller caller) =>
        string.Equals(caller.Scope, McpScopes.AllOrders, StringComparison.Ordinal) ? null : caller.TokenId;
}
