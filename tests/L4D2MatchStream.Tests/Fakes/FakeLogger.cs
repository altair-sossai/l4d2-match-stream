using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace L4D2MatchStream.Tests.Fakes;

// Keeps the lines that were logged. They can come from other threads, as what a program says does.
public class FakeLogger<T> : ILogger<T>
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ConcurrentQueue<string> Errors { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var line = formatter(state, exception);

        Lines.Enqueue(line);

        if (logLevel == LogLevel.Error)
            Errors.Enqueue(line);
    }
}
