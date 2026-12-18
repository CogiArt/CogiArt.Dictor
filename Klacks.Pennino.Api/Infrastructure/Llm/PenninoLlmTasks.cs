// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Llm;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// The two tasks Pennino lets the owner give their own model in the LLM area of Klacks.Common: <see cref="Writing"/> (orders become
/// drafts; without a model of its own it uses the default model) and the speech post-processing (owner decision O1, 2026-12-18: one
/// call smooths and corrects dictated text with a fast model the owner picks; never falls back, so no model chosen for it means
/// dictated text is neither smoothed nor corrected). The writing label is Pennino's text, the post-processing label the library's.
/// </summary>
public static class PenninoLlmTasks
{
    public const string Writing = "writing";
    public const string WritingLabelKey = "settings.ai.task.writing";
    public const string SpeechPostProcessLabelKey = "ai-settings.task.label.speech-postprocess";

    public static IList<KcLlmTask> All =>
    [
        new KcLlmTask(Writing, WritingLabelKey),
        new KcLlmTask(LlmTaskKeys.SpeechPostProcess, SpeechPostProcessLabelKey, FallbackToDefault: false),
    ];
}
