// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Domain.Models.Orders;

/// <summary>
/// The document made in one round of an order: its template and file format, the subject (or title) used for lists and the file
/// name, the template fields as JSON (offer totals computed by the server), the Markdown body, who composed it, whether a page
/// preview exists, its state, and whether it holds values the owner typed in for Auditus placeholders (set by the fill and kept by every
/// later draft of the order, because a revision hands the latest draft to the model). Only a draft awaiting release can be released
/// or discarded.
/// </summary>
public class Draft
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public int Round { get; set; }

    public DraftState State { get; set; }

    public DateTime CreatedUtc { get; set; }

    public ComposerKind ComposedBy { get; set; }

    [MaxLength(OrderLimits.TemplateKeyMaxLength)]
    public string TemplateKey { get; set; } = string.Empty;

    public DraftFormat Format { get; set; }

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Subject { get; set; } = string.Empty;

    public string FieldsJson { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool PreviewAvailable { get; set; }

    public bool InsertedValues { get; set; }
}
