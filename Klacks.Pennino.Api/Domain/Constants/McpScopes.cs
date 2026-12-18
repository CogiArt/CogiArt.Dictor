// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The two token scopes of Pennino's MCP access, the former token visibility: <see cref="OwnOrders"/> (the default) sees only the
/// orders started with this token, <see cref="AllOrders"/> every order. Stored in the scope column of the library's token table; the
/// migration of 2026-12-18 wrote visibility 0 as <see cref="OwnOrders"/> and 1 as <see cref="AllOrders"/>.
/// </summary>
public static class McpScopes
{
    public const string OwnOrders = "own-orders";
    public const string AllOrders = "all-orders";

    public static IReadOnlyList<string> All { get; } = [OwnOrders, AllOrders];
}
