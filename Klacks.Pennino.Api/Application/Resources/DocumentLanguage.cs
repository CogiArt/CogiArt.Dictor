// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One language Pennino writes documents in: the ISO 639-1 code and the fixed labels printed by the application. The name the
/// model reads comes from the .NET culture of the code; the name the person reads comes from the browser in the UI language. Dates
/// and amounts follow the country of the person's address (<see cref="DocumentCulture"/>), never the language alone.
/// </summary>
/// <param name="Code">The ISO 639-1 code, such as "fr"</param>
/// <param name="Labels">The printed labels of offers and of the total row of a sheet</param>
public sealed record DocumentLanguage(string Code, OfferLabels Labels);
