// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Enums;

/// <summary>
/// Which orders an MCP access token may list, read and revise: only the orders that were created with this token (the default), or
/// all orders of the owner. Stored as a number; values are only ever appended.
/// </summary>
public enum McpVisibility
{
    OwnOrders = 0,
    AllOrders = 1,
}
