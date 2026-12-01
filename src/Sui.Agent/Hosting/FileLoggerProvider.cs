using System.Globalization;

namespace Sui.Agent.Hosting;

/// <summary>
/// Log en archivo, uno por día (agent-AAAAMMDD.log), conservando los últimos 7 días.
/// Implementación propia y mínima para no sumar dependencias. Un fallo de disco nunca
/// detiene al agente. Otros procesos pueden leer el archivo mientras se escribe.
/// </summary>
public sealed class FileLoggerProvider(string directory, TimeProvider time, int retentionDays = 7) : ILoggerProvider
{
    private readonly Lock _lock = new();
    private StreamWriter? _writer;
    private DateOnly _day;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
        lock (_lock)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }

    private void Write(string category, LogLevel level, string message, Exception? exception)
    {
        var now = time.GetLocalNow();
        lock (_lock)
        {
            try
            {
                var writer = WriterFor(DateOnly.FromDateTime(now.DateTime));
                writer.WriteLine($"{now:yyyy-MM-dd HH:mm:ss.fff zzz} [{LevelName(level)}] {ShortCategory(category)}: {message}");
                if (exception is not null)
                {
                    writer.WriteLine(exception);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Sin disco o archivo bloqueado: se pierde esta línea, el agente sigue.
            }
        }
    }

    private StreamWriter WriterFor(DateOnly day)
    {
        if (_writer is not null && day == _day)
        {
            return _writer;
        }

        _writer?.Dispose();
        _writer = null;
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, $"agent-{day:yyyyMMdd}.log");
        var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        _writer = new StreamWriter(stream) { AutoFlush = true };
        _day = day;
        DeleteExpired(day);
        return _writer;
    }

    private void DeleteExpired(DateOnly today)
    {
        var oldestKept = today.AddDays(-(retentionDays - 1));
        foreach (var file in Directory.EnumerateFiles(directory, "agent-*.log"))
        {
            var stamp = Path.GetFileNameWithoutExtension(file)["agent-".Length..];
            if (DateOnly.TryParseExact(stamp, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                && day < oldestKept)
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    // Se intentará de nuevo al cambiar de día.
                }
            }
        }
    }

    private static string LevelName(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "---",
    };

    private static string ShortCategory(string category)
    {
        var dot = category.LastIndexOf('.');
        return dot < 0 ? category : category[(dot + 1)..];
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                provider.Write(category, logLevel, formatter(state, exception), exception);
            }
        }
    }
}
