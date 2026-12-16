// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// A model answer that could be read: the subject, the salutation and closing when the model wrote them, and the Markdown body.
/// </summary>
public sealed record ParsedLetterAnswer(string Subject, string? Salutation, string? Closing, string Body);
