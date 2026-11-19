using Sui.Shared.Pairing;

namespace Sui.Api.Data.Entities;

/// <summary>Enlace entre la sesión de un celular y un PC.</summary>
public sealed class Link
{
    public Guid Id { get; set; }

    public Guid DeviceId { get; set; }

    public Device Device { get; set; } = null!;

    /// <summary>Sesión móvil (<see cref="UserSession"/>) que canjeó el código.</summary>
    public Guid MobileSessionId { get; set; }

    public UserSession MobileSession { get; set; } = null!;

    public LinkStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? RevokedReason { get; set; }
}
