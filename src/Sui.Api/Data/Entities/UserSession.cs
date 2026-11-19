using Sui.Shared.Auth;

namespace Sui.Api.Data.Entities;

/// <summary>
/// Una sesión iniciada en un cliente (la web o un celular). Agrupa los refresh tokens
/// que se van rotando. Cerrar sesión revoca la sesión entera.
/// El enlace de un celular con un PC pertenece a una sesión móvil concreta.
/// </summary>
public sealed class UserSession
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public ClientType ClientType { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? RevokedReason { get; set; }

    public List<RefreshToken> RefreshTokens { get; } = [];

    public bool IsRevoked => RevokedAt is not null;
}
