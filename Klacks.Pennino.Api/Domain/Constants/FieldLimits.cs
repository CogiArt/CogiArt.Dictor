// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Maximum lengths of stored text columns.
/// </summary>
public static class FieldLimits
{
    public const int PasswordHashLength = 500;
    public const int SessionTokenHashLength = 64;
}
