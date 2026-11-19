using Microsoft.AspNetCore.SignalR;
using Sui.Shared.Realtime;

namespace Sui.Api.Realtime;

/// <summary>Envía los eventos de presencia a los clientes conectados al hub.</summary>
public interface IPresenceNotifier
{
    /// <summary>Avisa a la web y al celular del dueño de que su PC se conectó o desconectó.</summary>
    Task DevicePresenceChangedAsync(Guid ownerUserId, DevicePresenceEvent change);

    /// <summary>Avisa al dueño (web y celular) y al PC de un cambio en un enlace.</summary>
    Task LinkStatusChangedAsync(Guid ownerUserId, LinkStatusEvent change);
}

public sealed class PresenceNotifier(IHubContext<PresenceHub, IPresenceClient> hub) : IPresenceNotifier
{
    public Task DevicePresenceChangedAsync(Guid ownerUserId, DevicePresenceEvent change) =>
        hub.Clients.Group(HubGroups.ForUser(ownerUserId)).DevicePresenceChanged(change);

    public Task LinkStatusChangedAsync(Guid ownerUserId, LinkStatusEvent change) =>
        hub.Clients
            .Groups([HubGroups.ForUser(ownerUserId), HubGroups.ForDevice(change.DeviceId)])
            .LinkStatusChanged(change);
}

/// <summary>
/// Grupos de SignalR. Cada usuario tiene un grupo (todas sus sesiones: web y celular)
/// y cada PC tiene el suyo.
/// </summary>
public static class HubGroups
{
    public static string ForUser(Guid userId) => $"user:{userId}";

    public static string ForDevice(Guid deviceId) => $"device:{deviceId}";
}
