// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A logger provider and logger in one that records the formatted text and the exception of every entry at any level, for tests that
/// prove a value never reaches the log.
/// </summary>
/// <param name="entries">The shared record of all loggers of the provider</param>
internal sealed class TextCapturingLogger(ConcurrentQueue<string> entries) : ILoggerProvider, ILogger
{
    internal TextCapturingLogger()
        : this(new ConcurrentQueue<string>())
    {
    }

    internal IReadOnlyList<string> Entries => entries.ToList();

    public ILogger CreateLogger(string categoryName) => new TextCapturingLogger(entries);

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        entries.Enqueue(formatter(state, exception) + " " + state + " " + exception);

    public void Dispose()
    {
    }
}
