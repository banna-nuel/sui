namespace Sui.Api.Realtime;

/// <summary>
/// Sabe qué PCs y qué celulares tienen al menos una conexión abierta al hub.
/// Vive en memoria: con varias instancias de la API (Fase 8) habrá que moverlo a un
/// almacén compartido (por ejemplo, el backplane de Azure SignalR o Redis).
/// </summary>
public sealed class PresenceTracker
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, int> _deviceConnections = [];
    private readonly Dictionary<Guid, int> _mobileSessionConnections = [];

    /// <returns>true si es la primera conexión: el PC acaba de ponerse en línea.</returns>
    public bool AddDeviceConnection(Guid deviceId) => Add(_deviceConnections, deviceId);

    /// <returns>true si era la última conexión: el PC acaba de quedar sin conexión.</returns>
    public bool RemoveDeviceConnection(Guid deviceId) => Remove(_deviceConnections, deviceId);

    public bool IsDeviceOnline(Guid deviceId) => Contains(_deviceConnections, deviceId);

    /// <returns>true si es la primera conexión de esa sesión móvil.</returns>
    public bool AddMobileConnection(Guid sessionId) => Add(_mobileSessionConnections, sessionId);

    /// <returns>true si era la última conexión de esa sesión móvil.</returns>
    public bool RemoveMobileConnection(Guid sessionId) => Remove(_mobileSessionConnections, sessionId);

    public bool IsMobileConnected(Guid sessionId) => Contains(_mobileSessionConnections, sessionId);

    private bool Add(Dictionary<Guid, int> connections, Guid id)
    {
        lock (_lock)
        {
            connections.TryGetValue(id, out var count);
            connections[id] = count + 1;
            return count == 0;
        }
    }

    private bool Remove(Dictionary<Guid, int> connections, Guid id)
    {
        lock (_lock)
        {
            if (!connections.TryGetValue(id, out var count))
            {
                return false;
            }

            if (count <= 1)
            {
                connections.Remove(id);
                return true;
            }

            connections[id] = count - 1;
            return false;
        }
    }

    private bool Contains(Dictionary<Guid, int> connections, Guid id)
    {
        lock (_lock)
        {
            return connections.ContainsKey(id);
        }
    }
}
