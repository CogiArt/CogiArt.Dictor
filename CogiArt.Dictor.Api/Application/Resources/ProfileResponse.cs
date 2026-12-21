// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Models;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// The owner's own details of <c>GET/PUT api/settings/profile</c>, with the document languages and the countries the settings offer
/// (codes only; the UI shows their names in the UI language).
/// </summary>
public sealed record ProfileResponse(
    string Sender,
    string Place,
    string Country,
    string Signature,
    string Language,
    IReadOnlyList<string> Languages,
    IReadOnlyList<string> Countries)
{
    /// <param name="profile">The stored details</param>
    public static ProfileResponse Of(OwnerProfile profile) =>
        new(profile.Sender, profile.Place, profile.Country, profile.Signature, profile.Language, DocumentLanguageCatalog.Codes, ProfileCountries.All);
}
