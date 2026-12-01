namespace Sui.Agent.Lifecycle;

/// <summary>Esperas del agente. Las pruebas la reemplazan para avanzar paso a paso.</summary>
public interface IAgentDelay
{
    Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken);
}

public sealed class TimeProviderDelay(TimeProvider time) : IAgentDelay
{
    public Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(delay, time, cancellationToken);
}

/// <summary>Número entre 0 y 1 para el jitter. Las pruebas fijan el valor.</summary>
public sealed class JitterSource(Func<double> next)
{
    public static JitterSource Random { get; } = new(System.Random.Shared.NextDouble);

    public double Next() => Math.Clamp(next(), 0, 1);
}

/// <summary>
/// Esperas entre reintentos. Todas llevan jitter de +-20 % para que muchos PCs no reintenten a la vez.
/// </summary>
public static class Backoff
{
    private static readonly double[] ClaimPollSeconds = [2, 3, 5, 8, 13, 15];

    public static readonly TimeSpan MaxReconnectDelay = TimeSpan.FromSeconds(60);

    /// <summary>Consulta "¿ya me vincularon?": 2, 3, 5, 8, 13 y luego cada 15 s.</summary>
    public static TimeSpan ClaimPoll(int attempt, double random) =>
        TimeSpan.FromSeconds(WithJitter(ClaimPollSeconds[Math.Clamp(attempt, 0, ClaimPollSeconds.Length - 1)], random));

    /// <summary>Reconexión y errores de red: 1, 2, 4, 8, 16, 32 y como máximo 60 s.</summary>
    public static TimeSpan Reconnect(int attempt, double random)
    {
        var seconds = Math.Min(MaxReconnectDelay.TotalSeconds, Math.Pow(2, Math.Clamp(attempt, 0, 10)));
        return TimeSpan.FromSeconds(Math.Min(MaxReconnectDelay.TotalSeconds, WithJitter(seconds, random)));
    }

    private static double WithJitter(double seconds, double random) => seconds * (0.8 + (0.4 * random));
}

/// <summary>Límite de aperturas del navegador en una ventana deslizante de una hora.</summary>
public sealed class BrowserOpenLimiter(int maxPerHour)
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);
    private readonly Queue<DateTimeOffset> _opens = new();

    /// <summary>null si se puede abrir ya; si no, cuándo se podrá.</summary>
    public DateTimeOffset? NextAllowedAt(DateTimeOffset now)
    {
        while (_opens.Count > 0 && now - _opens.Peek() >= Window)
        {
            _opens.Dequeue();
        }

        return _opens.Count < Math.Max(1, maxPerHour) ? null : _opens.Peek() + Window;
    }

    public void Record(DateTimeOffset now) => _opens.Enqueue(now);
}
