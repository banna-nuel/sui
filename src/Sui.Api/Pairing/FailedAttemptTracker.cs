using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Sui.Api.Pairing;

/// <summary>
/// Cuenta los intentos fallidos de canjear un código, por usuario y por IP.
/// Al llegar al máximo dentro de la ventana de tiempo, bloquea los intentos (incluso con un
/// código correcto) hasta que el fallo más antiguo que cuenta salga de la ventana.
/// Vive en memoria: con varias instancias de la API (Fase 8) habrá que compartirlo.
/// </summary>
public sealed class FailedAttemptTracker(TimeProvider time, IOptions<PairingOptions> options)
{
    private const int CleanupThreshold = 10_000;

    private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _failures = new();

    private int MaxFailures => options.Value.MaxFailedAttempts;

    private TimeSpan Window => TimeSpan.FromMinutes(options.Value.FailedAttemptWindowMinutes);

    /// <returns>Cuánto falta para poder volver a intentar, o null si no hay bloqueo.</returns>
    public TimeSpan? GetLockoutRemaining(string key)
    {
        if (!_failures.TryGetValue(key, out var failures))
        {
            return null;
        }

        var now = time.GetUtcNow();
        lock (failures)
        {
            RemoveExpired(failures, now);
            if (failures.Count < MaxFailures)
            {
                return null;
            }

            var unlockAt = failures[failures.Count - MaxFailures] + Window;
            return unlockAt - now;
        }
    }

    public void RegisterFailure(string key)
    {
        var now = time.GetUtcNow();
        var failures = _failures.GetOrAdd(key, _ => []);

        lock (failures)
        {
            RemoveExpired(failures, now);
            failures.Add(now);
        }

        if (_failures.Count > CleanupThreshold)
        {
            RemoveIdleKeys(now);
        }
    }

    private void RemoveExpired(List<DateTimeOffset> failures, DateTimeOffset now) =>
        failures.RemoveAll(failedAt => now - failedAt >= Window);

    /// <summary>Evita que la memoria crezca sin límite con IPs que ya no intentan nada.</summary>
    private void RemoveIdleKeys(DateTimeOffset now)
    {
        foreach (var (key, failures) in _failures)
        {
            lock (failures)
            {
                RemoveExpired(failures, now);
                if (failures.Count == 0)
                {
                    _failures.TryRemove(key, out _);
                }
            }
        }
    }
}
