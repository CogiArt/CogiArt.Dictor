// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Llm;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// The two tasks Pennino lets the owner give their own model in the LLM area of Klacks.Common: <see cref="Writing"/> (orders become
/// drafts; without a model of its own it uses the default model) and the speech correction (never falls back: no model chosen for it
/// means dictated text is not corrected). The label keys name Pennino's texts.
/// </summary>
public static class PenninoLlmTasks
{
    public const string Writing = "writing";
    public const string WritingLabelKey = "settings.ai.task.writing";
    public const string SpeechCorrectionLabelKey = "settings.ai.task.speech-correction";

    public static IList<KcLlmTask> All =>
    [
        new KcLlmTask(Writing, WritingLabelKey),
        new KcLlmTask(LlmTaskKeys.SpeechCorrection, SpeechCorrectionLabelKey, FallbackToDefault: false),
    ];
}
