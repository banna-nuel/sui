namespace Sui.Api.Data.Entities;

/// <summary>
/// Registro de auditoría de eventos de seguridad (logins, vinculaciones, emparejamientos,
/// revocaciones). Nunca contiene contraseñas, tokens ni códigos.
/// </summary>
public sealed class AuditLog
{
    public Guid Id { get; set; }

    /// <summary>Usuario relacionado. Null en eventos anónimos (por ejemplo, un login con email desconocido).</summary>
    public Guid? UserId { get; set; }

    public required string EventType { get; set; }

    public string? Detail { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }
}
