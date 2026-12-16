// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The result of a command that can be refused: either a value or one of the <see cref="Constants.ErrorCodes"/>.
/// </summary>
/// <param name="Value">The result when the command succeeded</param>
/// <param name="ErrorCode">The refusal code; null on success</param>
/// <param name="Reason">A fixed detail of the refusal (the kind of a failed model call); null otherwise</param>
public sealed record Outcome<T>(T? Value, string? ErrorCode, string? Reason = null)
{
    public bool Succeeded => ErrorCode is null;

    public static Outcome<T> Ok(T value) => new(value, null);

    public static Outcome<T> Fail(string errorCode, string? reason = null) => new(default, errorCode, reason);
}
