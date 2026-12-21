// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A new draft whose files are already on disk, before its rows are stored.
/// </summary>
/// <param name="Draft">The draft row (order id and round are set when it is stored)</param>
/// <param name="Files">The primary file (Word, Excel, PowerPoint or Markdown) and, when the preview worked, the PDF preview</param>
public sealed record BuiltDraft(Draft Draft, IReadOnlyList<DraftFile> Files);
