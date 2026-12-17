// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// The table of the MCP access tokens, its unique hash index, the check that the hash is 64 lower-case hex characters, and the lock a
/// token creation takes for the rest of its transaction: the mode conflicts with itself, so two creations count and insert one after
/// the other, while reads of the table (the sign-in lookup, the list) go on.
/// </summary>
public static class McpTokenTables
{
    public const string Token = "mcp_access_token";
    public const string TokenHashIndex = "ux_mcp_access_token_token_hash";
    public const string TokenHashCheckName = "ck_mcp_access_token_token_hash";
    public const string TokenHashCheck = "token_hash ~ '^[0-9a-f]{64}$'";
    public const string LockSql = $"LOCK TABLE {Token} IN SHARE ROW EXCLUSIVE MODE";
}
