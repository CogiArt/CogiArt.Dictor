// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The numbers of the sign-in brake: the first <see cref="FreeFailures"/> wrong passwords in a row cost nothing; from then on every
/// wrong password locks the sign-in for <see cref="FirstDelaySeconds"/> second, doubled with every further one, at most
/// <see cref="MaxDelaySeconds"/> seconds.
/// </summary>
public static class LoginBrakeDefaults
{
    public const int FreeFailures = 4;
    public const int FirstDelaySeconds = 1;
    public const int MaxDelaySeconds = 60;
}
