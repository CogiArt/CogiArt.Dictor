// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>The only details of the owner that may reach a model.</summary>
/// <param name="CallName">How to call the person in a question back; null when not stated</param>
/// <param name="AddressForm">Informal or formal address in a question back; null when not stated</param>
/// <param name="WritingForm">The writing form (gender); null when not stated</param>
public sealed record PersonDetails(string? CallName, string? AddressForm, string? WritingForm)
{
    public override string ToString() => nameof(PersonDetails);
}
