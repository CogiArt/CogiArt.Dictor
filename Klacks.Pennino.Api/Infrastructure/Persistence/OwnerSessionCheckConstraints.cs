// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// The tables <c>owner_account</c> and <c>owner_session</c> and the rules the database keeps on them: one owner row only, the idle and
/// the absolute end of a session lie after the sign-in, and the token hash is lower-case hex of fixed length. Also the statement that
/// locks the owner row for the rest of a transaction, so a new session and a password change run one after the other.
/// </summary>
public static class OwnerSessionCheckConstraints
{
    public const string OwnerTable = "owner_account";
    public const string OwnerSingleRowName = "ck_owner_account_single_row";
    public const string Table = "owner_session";
    public const string TokenHashIndexName = "ix_owner_session_token_hash";
    public const string OwnerIndexName = "ix_owner_session_owner_id";

    public const string ExpiryName = "ck_owner_session_expiry";
    public const string TokenHashName = "ck_owner_session_token_hash";

    public const string OwnerRowLockSql = "SELECT password_hash AS \"Value\" FROM owner_account WHERE id = {0} FOR UPDATE";

    public static string OwnerSingleRow { get; } = $"id = {SingleRowIds.OwnerAccount}";

    public static string Expiry { get; } = "idle_expires_utc > created_utc AND absolute_expires_utc > created_utc";

    public static string TokenHash { get; } = "token_hash ~ '^[0-9a-f]{" + FieldLimits.SessionTokenHashLength + "}$'";
}
