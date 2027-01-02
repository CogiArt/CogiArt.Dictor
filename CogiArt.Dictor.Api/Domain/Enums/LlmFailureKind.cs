// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Enums;

public enum LlmFailureKind
{
    None = 0,
    Unauthorized = 1,
    NotFound = 2,
    RateLimited = 3,
    Unreachable = 4,
    Timeout = 5,
    ProviderError = 6,
    EmptyAnswer = 7,
    InvalidAnswer = 9,
    UnknownCode = 10,
    OwnValuesUnknown = 11,
}
