// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// The owner's details Dictor asks the house for. Call name, form of address and writing form may reach the model; street, postal
/// code, town, country, phone, first and last name are for the letterhead and the signature of a document and for replacing them in what goes
/// to a model in the cloud; Dictor itself puts none of them into a request.
/// </summary>
public static class DictorAboutMe
{
    public static readonly IReadOnlyList<AboutMeKind> Requested =
    [
        AboutMeKind.CallName, AboutMeKind.AddressForm, AboutMeKind.Gender,
        AboutMeKind.Street, AboutMeKind.PostalCode, AboutMeKind.HomeTown, AboutMeKind.Country, AboutMeKind.Phone,
        AboutMeKind.FirstName, AboutMeKind.LastName,
    ];
}
