// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Models.Documents;

/// <summary>
/// The fields of a letter. Multi-line fields use line breaks between lines. The date line is not a field: the renderer writes the
/// place (<see cref="Place"/>, or the configured place when it is blank) and the date of the rendering, in the culture
/// <see cref="CultureName"/> with <see cref="DateFormat"/> (both blank: the configured culture and the default format).
/// </summary>
public sealed record LetterContent
{
    public string Sender { get; init; } = string.Empty;

    public string Recipient { get; init; } = string.Empty;

    public string Place { get; init; } = string.Empty;

    public string Subject { get; init; } = string.Empty;

    public string Salutation { get; init; } = string.Empty;

    public IReadOnlyList<DocumentBlock> Body { get; init; } = [];

    public string Closing { get; init; } = string.Empty;

    public string SignatureName { get; init; } = string.Empty;

    public string CultureName { get; init; } = string.Empty;

    public string DateFormat { get; init; } = string.Empty;
}
