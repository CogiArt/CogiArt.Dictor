// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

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
