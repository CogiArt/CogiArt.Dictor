// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A logger provider and logger in one that records the category and level of every entry the host's filters let through, never the
/// text.
/// </summary>
/// <param name="entries">The shared record of all loggers of the provider</param>
/// <param name="category">The category of this logger; empty for the provider itself</param>
internal sealed class CapturingLogger(ConcurrentQueue<(string Category, LogLevel Level)> entries, string category) : ILoggerProvider, ILogger
{
    internal CapturingLogger()
        : this(new ConcurrentQueue<(string Category, LogLevel Level)>(), string.Empty)
    {
    }

    internal IReadOnlyList<(string Category, LogLevel Level)> Entries => entries.ToList();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(entries, categoryName);

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        entries.Enqueue((category, logLevel));

    public void Dispose()
    {
    }
}
