// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Models;

/// <summary>
/// The owner's own details ("Meine Angaben", table <c>owner_profile</c>, one row): the sender block, the place of the date line, the
/// signature name, the country of the address (date and number format of documents) and the default language of new documents. Every letter and offer takes them from here, never from the order.
/// </summary>
public class OwnerProfile
{
    public int Id { get; set; }

    [MaxLength(ProfileLimits.SenderMaxLength)]
    public string Sender { get; set; } = string.Empty;

    [MaxLength(ProfileLimits.PlaceMaxLength)]
    public string Place { get; set; } = string.Empty;

    [MaxLength(ProfileLimits.SignatureMaxLength)]
    public string Signature { get; set; } = string.Empty;

    [MaxLength(ProfileLimits.LanguageMaxLength)]
    public string Language { get; set; } = DocumentLanguages.Default;

    [MaxLength(ProfileLimits.CountryLength)]
    public string Country { get; set; } = ProfileCountries.Default;

    public DateTime UpdatedUtc { get; set; }
}
