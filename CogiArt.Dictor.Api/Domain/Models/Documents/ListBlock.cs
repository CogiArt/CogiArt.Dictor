// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Domain.Models.Documents;

/// <summary>
/// A bullet or numbered list; a numbered list starts at <see cref="Start"/>.
/// </summary>
/// <param name="Kind">Bullet or numbered</param>
/// <param name="Items">The items in order</param>
/// <param name="Start">The number of the first item of a numbered list; ignored for bullets</param>
public sealed record ListBlock(ListKind Kind, IReadOnlyList<ListItem> Items, int Start = DocumentBlockLimits.FirstListNumber) : DocumentBlock;
