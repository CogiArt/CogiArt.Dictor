// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// A filing with the order, subject and file format of its draft, as the filing reader returns it.
/// </summary>
public sealed record FilingView(Filing Filing, Guid OrderId, string Subject, DraftFormat Format);
