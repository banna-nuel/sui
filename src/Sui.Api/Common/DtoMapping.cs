using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Pairing;
using Sui.Shared.Realtime;

namespace Sui.Api.Common;

/// <summary>Convierte entidades en los DTOs de Sui.Shared que ven los clientes.</summary>
public static class DtoMapping
{
    public static UserDto ToDto(this User user) =>
        new(user.Id, user.Email, user.CreatedAt);

    public static DeviceDto ToDto(this Device device, PresenceTracker presence) =>
        new(
            device.Id,
            device.Name,
            device.Status,
            presence.IsDeviceOnline(device.Id),
            device.LastSeenAt,
            device.CreatedAt);

    /// <summary>Requiere que <see cref="Link.Device"/> esté cargado.</summary>
    public static LinkDto ToDto(this Link link, PresenceTracker presence) =>
        new(
            link.Id,
            link.DeviceId,
            link.Device.Name,
            link.Status,
            presence.IsDeviceOnline(link.DeviceId),
            presence.IsMobileConnected(link.MobileSessionId),
            link.CreatedAt,
            link.RevokedAt);

    public static LinkStatusEvent ToStatusEvent(this Link link, PresenceTracker presence) =>
        new(link.Id, link.DeviceId, link.Status, presence.IsMobileConnected(link.MobileSessionId));
}
