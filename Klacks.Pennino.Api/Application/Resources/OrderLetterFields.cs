// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The letter fields of an order as typed in the form; multi-line fields use line breaks.
/// </summary>
public sealed record OrderLetterFields(
    string Subject,
    string Sender,
    string Recipient,
    string Place,
    string Salutation,
    string Closing,
    string Signature);
