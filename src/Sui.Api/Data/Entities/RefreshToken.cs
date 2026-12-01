namespace Sui.Api.Data.Entities;

/// <summary>
/// Refresh token rotativo. Cada uso lo marca como usado y emite uno nuevo en la misma sesión.
/// Si alguien presenta un token ya usado, se asume robo y se revoca la sesión completa.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public UserSession Session { get; set; } = null!;

    /// <summary>Hash HMAC del token. El token en claro nunca se guarda.</summary>
    public required string TokenHash { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    /// <summary>Momento en que se rotó. Null mientras sigue vigente.</summary>
    public DateTime? UsedAt { get; set; }

    /// <summary>El token que se emitió al rotar este (su sucesor).</summary>
    public Guid? ReplacedByTokenId { get; set; }

    /// <summary>
    /// Invalidado sin haberse usado: pasa cuando un reintento dentro de la ventana de tolerancia
    /// presenta el token anterior y este sucesor queda descartado.
    /// </summary>
    public DateTime? RevokedAt { get; set; }
}
