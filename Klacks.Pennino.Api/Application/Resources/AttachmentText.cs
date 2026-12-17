// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The text of one attachment as the planner gets it.
/// </summary>
/// <param name="Round">The round whose message carried the file</param>
/// <param name="FileName">The shown file name (untrusted, cleaned again by the prompt builder)</param>
/// <param name="Text">The extracted text</param>
/// <param name="Truncated">True when the text was cut at upload</param>
public sealed record AttachmentText(int Round, string FileName, string Text, bool Truncated)
{
    public override string ToString() => $"{nameof(AttachmentText)} {Round}";
}
