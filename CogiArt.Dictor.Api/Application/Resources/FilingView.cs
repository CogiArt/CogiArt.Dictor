// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A filing with the order, subject, file format, template and body of its draft, as the filing reader returns it.
/// </summary>
public sealed record FilingView(Filing Filing, Guid OrderId, string Subject, DraftFormat Format, string TemplateKey, string Body);
