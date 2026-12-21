// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Enums;

public enum DraftState
{
    AwaitingRelease = 0,
    Released = 1,
    Superseded = 2,
    Discarded = 3,
}
