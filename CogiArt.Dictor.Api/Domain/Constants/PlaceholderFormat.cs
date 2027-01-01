// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// The shape of an Auditus pseudonymisation placeholder (Auditus <c>PseudonymTokenShape</c> and <c>PseudonymDefaults</c>), the one
/// pattern every placeholder check of Dictor uses: a prefix in capitals (NAME, MAIL, TEL, URL, IBAN, AHV, REF, ADDR), an ASCII hyphen,
/// exactly four ASCII digits and an optional hyphen with one digit (a name part). A name may carry a possessive s right after it,
/// which is not part of the placeholder and stays when it is replaced. A placeholder must not touch a letter or digit on either side,
/// so any other prefix (for example EMAIL) and lower case are no placeholder. Also the limits of the values the owner types in.
/// </summary>
public static class PlaceholderFormat
{
    public const string TokenGroup = "token";

    public const string Pattern =
        @"(?<![\p{L}\p{N}])(?<" + TokenGroup + @">NAME-[0-9]{4}(?:-[0-9])?(?=s?(?![\p{L}\p{N}]))"
        + @"|(?:MAIL|TEL|URL|IBAN|AHV|REF|ADDR)-[0-9]{4}(?:-[0-9])?(?![\p{L}\p{N}]))";

    public const int ValueMaxLength = 200;

    public const int MaxValuesPerRequest = 50;
}
