using Microsoft.Extensions.Logging;

namespace OnlineStore.Tests.Fakes;

public sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

// Fake ILogger<T>: замість виведення запам'ятовує записи, щоб тест міг перевірити рівень і текст.
internal sealed class ListLogger<T> : ILogger<T>
{
    private readonly List<LogEntry> _entries = new();

    public IReadOnlyList<LogEntry> Entries => _entries;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
    }
}
