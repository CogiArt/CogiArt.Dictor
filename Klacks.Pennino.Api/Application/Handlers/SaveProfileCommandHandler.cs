// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Saves the owner's own details. An unknown language is refused (invalidLanguage), a country outside the offered list too
/// (invalidCountry); values are stored trimmed, with line feeds only.
/// </summary>
/// <param name="profiles">Stores the details</param>
/// <param name="time">The update time</param>
public sealed class SaveProfileCommandHandler(IOwnerProfileRepository profiles, TimeProvider time)
    : IRequestHandler<SaveProfileCommand, Outcome<ProfileResponse>>
{
    private const string LineFeed = "\n";

    public async Task<Outcome<ProfileResponse>> Handle(SaveProfileCommand request, CancellationToken cancellationToken)
    {
        var language = string.IsNullOrWhiteSpace(request.Language) ? DocumentLanguages.Default : request.Language.Trim();
        if (!DocumentLanguageCatalog.IsKnown(language))
        {
            return Outcome<ProfileResponse>.Fail(ErrorCodes.InvalidLanguage);
        }

        var country = string.IsNullOrWhiteSpace(request.Country) ? ProfileCountries.Default : request.Country.Trim().ToUpperInvariant();
        if (!ProfileCountries.IsKnown(country))
        {
            return Outcome<ProfileResponse>.Fail(ErrorCodes.InvalidCountry);
        }

        var profile = new OwnerProfile
        {
            Id = SingleRowIds.OwnerProfile,
            Sender = Clean(request.Sender),
            Place = Clean(request.Place),
            Country = country,
            Signature = Clean(request.Signature),
            Language = language,
            UpdatedUtc = time.GetUtcNow().UtcDateTime,
        };
        await profiles.SaveAsync(profile, cancellationToken);
        return Outcome<ProfileResponse>.Ok(ProfileResponse.Of(profile));
    }

    private static string Clean(string? value) => (value ?? string.Empty).ReplaceLineEndings(LineFeed).Trim();
}
