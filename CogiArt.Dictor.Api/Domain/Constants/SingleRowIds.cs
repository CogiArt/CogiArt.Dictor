// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Fixed primary keys of Dictor's tables that hold at most one row (the owner row is the Auth area's, SingleOwnerId). The key and a check constraint keep a second row out, also when
/// two inserts race.
/// </summary>
public static class SingleRowIds
{
    public const int OwnerProfile = 1;
}
