// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Presentation.Requests;

/// <summary>
/// What the owner enters to create an MCP access token: a label (checked by the handler) and which orders the token may see (default:
/// only the orders created with it).
/// </summary>
public sealed class McpTokenInput
{
    public string? Label { get; init; }

    [EnumDataType(typeof(McpVisibility))]
    public McpVisibility Visibility { get; init; } = McpVisibility.OwnOrders;

    public override string ToString() => nameof(McpTokenInput);
}
