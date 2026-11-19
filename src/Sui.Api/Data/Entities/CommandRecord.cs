using Sui.Shared.Commands;

namespace Sui.Api.Data.Entities;

/// <summary>Registro de una herramienta ejecutada (o propuesta) en el PC. Se usa a partir de la Fase 5.</summary>
public sealed class CommandRecord
{
    public Guid Id { get; set; }

    public Guid LinkId { get; set; }

    public Link Link { get; set; } = null!;

    public required string ToolName { get; set; }

    /// <summary>Argumentos de la herramienta en JSON, tal como los validó el agente.</summary>
    public required string ArgumentsJson { get; set; }

    public RiskLevel RiskLevel { get; set; }

    public CommandStatus Status { get; set; }

    /// <summary>Sesión móvil que confirmó una acción de riesgo alto.</summary>
    public Guid? ConfirmedBySessionId { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public string? Result { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }
}
