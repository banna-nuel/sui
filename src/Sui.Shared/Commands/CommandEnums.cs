namespace Sui.Shared.Commands;

/// <summary>Nivel de riesgo de una herramienta (sección 9 del diseño).</summary>
public enum RiskLevel
{
    /// <summary>Se ejecuta directamente.</summary>
    Low = 1,

    /// <summary>Se ejecuta y queda visible en el historial.</summary>
    Medium = 2,

    /// <summary>Exige confirmación explícita en el celular antes de ejecutarse.</summary>
    High = 3,
}

public enum CommandStatus
{
    Pending = 1,
    AwaitingConfirmation = 2,
    Executing = 3,
    Succeeded = 4,
    Failed = 5,
    Cancelled = 6,
}
