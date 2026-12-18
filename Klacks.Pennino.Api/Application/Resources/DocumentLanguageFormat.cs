// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// How a document language writes dates and money: the culture of month names, the date pattern, and the group and decimal
/// separators of amounts.
/// </summary>
public sealed record DocumentLanguageFormat(string CultureName, string DatePattern, string GroupSeparator, string DecimalSeparator);
