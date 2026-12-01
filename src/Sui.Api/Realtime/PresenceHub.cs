using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Security;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Pairing;
using Sui.Shared.Realtime;

namespace Sui.Api.Realtime;

/// <summary>
/// Hub de presencia: solo informa del estado (PC en línea, celular conectado, desconexiones).
/// No tiene métodos que los clientes puedan llamar; los clientes solo escuchan.
/// El chat y la IA llegarán en la Fase 5.
/// </summary>
[Authorize(Policy = SuiPolicies.HubClient)]
public sealed class PresenceHub(
    SuiDbContext db,
    PresenceTracker presence,
    IPresenceNotifier notifier,
    TimeProvider time) : Hub<IPresenceClient>
{
    // Datos guardados en la conexión para saber qué limpiar al desconectar.
    private const string DeviceIdKey = "deviceId";
    private const string DeviceOwnerIdKey = "deviceOwnerId";
    private const string MobileSessionIdKey = "mobileSessionId";
    private const string UserIdKey = "userId";

    public override async Task OnConnectedAsync()
    {
        var accepted = Context.User!.IsDevice()
            ? await TryConnectDeviceAsync()
            : await TryConnectUserAsync();

        if (!accepted)
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(DeviceIdKey, out var deviceId) && deviceId is Guid device)
        {
            await DisconnectDeviceAsync(device, (Guid)Context.Items[DeviceOwnerIdKey]!);
        }

        if (Context.Items.TryGetValue(MobileSessionIdKey, out var sessionId) && sessionId is Guid session)
        {
            await DisconnectMobileAsync(session, (Guid)Context.Items[UserIdKey]!);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task<bool> TryConnectDeviceAsync()
    {
        var deviceId = Context.User!.GetDeviceId();
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == deviceId);

        // Un PC sin dueño todavía no tiene a quién avisar, y uno desvinculado ya no pertenece a nadie.
        if (device?.UserId is not { } ownerId || device.Status is DeviceStatus.Unclaimed or DeviceStatus.Removed)
        {
            return false;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.ForDevice(deviceId));
        Context.Items[DeviceIdKey] = deviceId;
        Context.Items[DeviceOwnerIdKey] = ownerId;

        if (presence.AddDeviceConnection(deviceId))
        {
            device.LastSeenAt = Now;
            await db.SaveChangesAsync();
            await notifier.DevicePresenceChangedAsync(
                ownerId, new DevicePresenceEvent(deviceId, IsOnline: true, device.LastSeenAt));
        }

        return true;
    }

    private async Task<bool> TryConnectUserAsync()
    {
        var user = Context.User!;
        var userId = user.GetUserId();
        var sessionId = user.GetSessionId();

        // El token de acceso puede seguir vigente unos minutos tras cerrar sesión: se comprueba la sesión.
        var sessionIsActive = await db.UserSessions
            .AnyAsync(s => s.Id == sessionId && s.UserId == userId && s.RevokedAt == null);
        if (!sessionIsActive)
        {
            return false;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.ForUser(userId));

        if (user.GetClientType() == ClientType.Mobile)
        {
            Context.Items[MobileSessionIdKey] = sessionId;
            Context.Items[UserIdKey] = userId;

            if (presence.AddMobileConnection(sessionId))
            {
                await NotifyMobileLinkChangedAsync(sessionId, userId);
            }
        }

        return true;
    }

    private async Task DisconnectDeviceAsync(Guid deviceId, Guid ownerId)
    {
        if (!presence.RemoveDeviceConnection(deviceId))
        {
            return;
        }

        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == deviceId);
        if (device is not null)
        {
            device.LastSeenAt = Now;
            await db.SaveChangesAsync();
        }

        await notifier.DevicePresenceChangedAsync(
            ownerId, new DevicePresenceEvent(deviceId, IsOnline: false, device?.LastSeenAt ?? Now));
    }

    private async Task DisconnectMobileAsync(Guid sessionId, Guid userId)
    {
        if (presence.RemoveMobileConnection(sessionId))
        {
            await NotifyMobileLinkChangedAsync(sessionId, userId);
        }
    }

    /// <summary>Avisa a la web y al PC de que el celular de un enlace activo se conectó o desconectó.</summary>
    private async Task NotifyMobileLinkChangedAsync(Guid sessionId, Guid userId)
    {
        var link = await db.Links
            .FirstOrDefaultAsync(l => l.MobileSessionId == sessionId && l.Status == LinkStatus.Active);

        if (link is not null)
        {
            await notifier.LinkStatusChangedAsync(userId, link.ToStatusEvent(presence));
        }
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
