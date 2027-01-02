// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Geo;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Reads the owner's details at the house, once per scope and fresh, and splits them into what a model may get and what only a
/// document gets. After an outage both are null, so Dictor says nothing about the owner and behaves as without a house.
/// </summary>
/// <param name="reader">The library's reader, registered with Dictor's kinds only</param>
public sealed class OwnerHouseDetails(IAboutMeReader reader)
{
    private Task<AboutMeDetails>? _read;

    public async Task<PersonDetails?> PersonAsync(CancellationToken cancellationToken) =>
        await ReadAsync(cancellationToken) is not { } details
            ? null
            : new PersonDetails(
                details.Of(AboutMeKind.CallName), details.Of(AboutMeKind.AddressForm), details.Of(AboutMeKind.Gender));

    public async Task<LetterheadDetails?> LetterheadAsync(CancellationToken cancellationToken) =>
        await ReadAsync(cancellationToken) is not { } details
            ? null
            : new LetterheadDetails(
                details.Of(AboutMeKind.Street),
                details.Of(AboutMeKind.PostalCode),
                details.Of(AboutMeKind.HomeTown),
                details.Of(AboutMeKind.Country),
                details.AllOf(AboutMeKind.Phone),
                details.Of(AboutMeKind.FirstName) is { } first && details.Of(AboutMeKind.LastName) is { } last ? $"{first} {last}" : null);

    /// <returns>The currency of the country of the address; null without a country or when the house cannot be had</returns>
    public async Task<string?> CurrencyAsync(CancellationToken cancellationToken) =>
        CountryProfiles.Resolve(await ReadAsync(cancellationToken)).Currency;

    private async Task<AboutMeDetails?> ReadAsync(CancellationToken cancellationToken)
    {
        var details = await (_read ??= reader.ReadAsync(fresh: true, cancellationToken));
        return details.Unreachable ? null : details;
    }
}
