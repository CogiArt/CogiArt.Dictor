// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Constants;

/// <summary>
/// Limits of a model's planning answer: the length of a question and of a body.
/// </summary>
public static class PlanLimits
{
    public const int QuestionMaxLength = 2000;
    public const int BodyMaxLength = 40000;
}
