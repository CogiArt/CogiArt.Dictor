// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Constants;

/// <summary>
/// The field names of the model's JSON answer (camelCase), and of the positions of an offer.
/// </summary>
public static class TemplateFieldNames
{
    public const string Subject = "subject";
    public const string Title = "title";
    public const string Recipient = "recipient";
    public const string Salutation = "salutation";
    public const string Closing = "closing";
    public const string Currency = "currency";
    public const string ValidUntil = "validUntil";
    public const string PaymentTerms = "paymentTerms";
    public const string Positions = "positions";

    public const string PositionDescription = "description";
    public const string PositionQuantity = "quantity";
    public const string PositionUnit = "unit";
    public const string PositionUnitPrice = "unitPrice";
}
