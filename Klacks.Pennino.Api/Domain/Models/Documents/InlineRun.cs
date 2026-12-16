// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Documents;

/// <summary>
/// A piece of text with one combination of bold, italic and underline.
/// </summary>
/// <param name="Text">The text, without markup</param>
/// <param name="Style">The formatting of the whole piece</param>
public sealed record InlineRun(string Text, InlineStyle Style = InlineStyle.None);
