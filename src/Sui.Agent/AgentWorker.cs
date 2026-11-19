namespace Sui.Agent;

/// <summary>
/// Trabajo en segundo plano del agente. Por ahora solo registra que arrancó y que se detuvo;
/// en la Fase 3 aquí vivirá la conexión saliente a la API.
/// </summary>
public sealed class AgentWorker(ILogger<AgentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Agente de Sui iniciado.");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Cancelación normal al detener el agente.
        }

        logger.LogInformation("Agente de Sui detenido.");
    }
}
