// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Size limits of the owner's own details: the sender block, the place and the signature, and the length of the language and the country code.
/// </summary>
public static class ProfileLimits
{
    public const int SenderMaxLength = 2000;
    public const int PlaceMaxLength = 200;
    public const int SignatureMaxLength = 2000;
    public const int LanguageMaxLength = 8;
    public const int CountryLength = 2;
}
