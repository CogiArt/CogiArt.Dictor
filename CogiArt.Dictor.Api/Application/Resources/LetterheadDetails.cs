// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>The details of the house that only the program puts into a document.</summary>
/// <param name="Street">Street and number</param>
/// <param name="PostalCode">Postal code</param>
/// <param name="Town">Home town</param>
/// <param name="Country">Country</param>
/// <param name="Phones">Phone numbers as the house gives them, with their label</param>
public sealed record LetterheadDetails(string? Street, string? PostalCode, string? Town, string? Country, IReadOnlyList<string> Phones)
{
    public override string ToString() => nameof(LetterheadDetails);
}
