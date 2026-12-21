// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.Extensions.Logging;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A logger that records the level, the formatted text and the structured values of every entry, so a test can prove which values an
/// entry carries.
/// </summary>
/// <typeparam name="T">The category type of the logger</typeparam>
internal sealed class StateCapturingLogger<T> : ILogger<T>
{
    internal List<(LogLevel Level, string Text, IReadOnlyDictionary<string, object?> Values)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
            ? pairs.ToDictionary(pair => pair.Key, pair => pair.Value)
            : new Dictionary<string, object?>();
        Entries.Add((logLevel, formatter(state, exception), values));
    }
}
