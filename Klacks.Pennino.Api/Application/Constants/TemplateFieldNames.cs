// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Constants;

/// <summary>
/// The field names of the model's JSON answer (camelCase), of the positions of an offer, of the sheets of an Excel draft and of the slides of a PowerPoint draft.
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
    public const string Sheets = "sheets";
    public const string Subtitle = "subtitle";
    public const string Slides = "slides";

    public const string PositionDescription = "description";
    public const string PositionQuantity = "quantity";
    public const string PositionUnit = "unit";
    public const string PositionUnitPrice = "unitPrice";

    public const string SheetName = "name";
    public const string SheetColumns = "columns";
    public const string SheetRows = "rows";
    public const string ColumnHeader = "header";
    public const string ColumnType = "type";
    public const string ColumnCurrency = "currency";
    public const string ColumnTotal = "total";
    public const string ColumnProduct = "product";

    public const string SlideLayout = "layout";
    public const string SlideTitle = "title";
    public const string SlideSubtitle = "subtitle";
    public const string SlideBullets = "bullets";
    public const string SlideLeft = "left";
    public const string SlideRight = "right";
    public const string SlideColumns = "columns";
    public const string SlideRows = "rows";
    public const string SlideNotes = "notes";
    public const string BulletText = "text";
    public const string BulletLevel = "level";
    public const string ColumnHeading = "heading";
}
