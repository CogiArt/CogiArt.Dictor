// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// The system prompt of the letter call, embedded from <c>Knowledge/compose-letter.md</c>.
/// </summary>
public static class ComposePrompt
{
    public const string ResourceName = "Pennino.Knowledge.compose-letter.md";

    private static readonly Lazy<string> Content = new(Load);

    public static string Text => Content.Value;

    private static string Load()
    {
        using var stream = typeof(ComposePrompt).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded prompt '{ResourceName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
