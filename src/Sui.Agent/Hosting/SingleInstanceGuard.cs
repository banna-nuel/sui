using System.Security.Cryptography;
using System.Text;

namespace Sui.Agent.Hosting;

/// <summary>
/// Una sola copia del agente por usuario y carpeta de estado (Mutex en el espacio de la sesión).
/// La carpeta forma parte del nombre para que las pruebas, con su propia carpeta, no choquen
/// con el agente real. Se libera en el mismo hilo que lo tomó.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex _mutex;

    private SingleInstanceGuard(Mutex mutex, bool isFirstInstance)
    {
        _mutex = mutex;
        IsFirstInstance = isFirstInstance;
    }

    public bool IsFirstInstance { get; }

    public static SingleInstanceGuard Acquire(string dataDirectory)
    {
        var key = Path.GetFullPath(dataDirectory).TrimEnd('\\', '/').ToUpperInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16];
        var mutex = new Mutex(initiallyOwned: false, $@"Local\Sui.Agent.{hash}");

        bool acquired;
        try
        {
            acquired = mutex.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            // La copia anterior terminó sin liberarlo (cierre forzado): ahora es nuestro.
            acquired = true;
        }

        return new SingleInstanceGuard(mutex, acquired);
    }

    public void Dispose()
    {
        if (IsFirstInstance)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
    }
}
