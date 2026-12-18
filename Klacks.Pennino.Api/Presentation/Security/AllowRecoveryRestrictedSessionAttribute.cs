// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Security;

/// <summary>
/// Marks a controller action a session opened with a recovery code may use: reading and normal writing work (a new order, an answer,
/// filling in placeholders). Everything that outlasts the owner's return (release, discard, the owner's details) stays unmarked and is
/// refused to such a session with 403 and <c>X-Kc-Restricted: recovery</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class AllowRecoveryRestrictedSessionAttribute : Attribute
{
}
