using Sui.Shared.Devices;
using Sui.Shared.Pairing;

namespace Sui.Shared.Realtime;

public static class HubPaths
{
    /// <summary>Hub de presencia y estado (PC en línea, celular conectado, desconexión).</summary>
    public const string Presence = "/hubs/presence";
}

/// <summary>
/// Mensajes que el servidor envía a los clientes del hub de presencia.
/// El nombre de cada método es el nombre del evento en SignalR.
/// </summary>
public interface IPresenceClient
{
    Task DevicePresenceChanged(DevicePresenceEvent change);

    Task LinkStatusChanged(LinkStatusEvent change);

    Task DeviceStatusChanged(DeviceStatusEvent change);

    Task DeviceRemoved(DeviceRemovedEvent change);
}

/// <summary>El usuario desvinculó el PC de su cuenta.</summary>
public sealed record DeviceRemovedEvent(Guid DeviceId);

/// <summary>El PC se pausó o se reanudó.</summary>
public sealed record DeviceStatusEvent(Guid DeviceId, DeviceStatus Status);

/// <summary>El PC se conectó o se desconectó.</summary>
public sealed record DevicePresenceEvent(Guid DeviceId, bool IsOnline, DateTime? LastSeenAt);

/// <summary>Un enlace se creó, se revocó o cambió la conexión del celular.</summary>
public sealed record LinkStatusEvent(Guid LinkId, Guid DeviceId, LinkStatus Status, bool MobileConnected);
