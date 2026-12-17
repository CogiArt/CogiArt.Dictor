// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Fixed primary keys of the tables that hold at most one row. The key and a check constraint keep a second row out, also when
/// two inserts race.
/// </summary>
public static class SingleRowIds
{
    public const int OwnerAccount = 1;

    public const int LlmSetting = 1;

    public const int OwnerProfile = 1;
}
