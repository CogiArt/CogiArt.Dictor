// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

public enum OwnerLoginResult
{
    SignedIn = 0,
    WrongPassword = 1,
    SetupRequired = 2,
    Braked = 3,
}
