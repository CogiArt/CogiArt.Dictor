// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Models.Documents;

/// <summary>
/// One block of a document body: a heading, a paragraph, a list, a table or a page break.
/// </summary>
public abstract record DocumentBlock;
