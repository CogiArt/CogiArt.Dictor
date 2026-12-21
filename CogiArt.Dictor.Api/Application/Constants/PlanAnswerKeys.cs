// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Constants;

/// <summary>
/// The top-level keys and action values of the model's planning answer.
/// </summary>
public static class PlanAnswerKeys
{
    public const string Action = "action";
    public const string Question = "question";
    public const string TemplateKey = "templateKey";
    public const string Language = "language";
    public const string RequestedLanguage = "requestedLanguage";
    public const string RecipientCountry = "recipientCountry";
    public const string Fields = "fields";
    public const string Body = "body";

    public const string DraftAction = "draft";
    public const string QuestionAction = "question";
}
