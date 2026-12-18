// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// Pennino's check constraint on the library's MCP token table (kept from Pennino's own table of 2026-12-17): the stored hash is
/// exactly 64 lower-case hex characters, so no row can hold a token string or another hash form.
/// </summary>
public static class McpTokenHashCheck
{
    public const string Name = "ck_mcp_access_token_token_hash";
    public const string Sql = "token_hash ~ '^[0-9a-f]{64}$'";
}
