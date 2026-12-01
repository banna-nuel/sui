using Sui.Agent.Lifecycle;

namespace Sui.Agent;

/// <summary>Trabajo en segundo plano del agente: ejecuta la máquina de estados hasta que se detiene.</summary>
public sealed class AgentWorker(AgentLifecycle lifecycle, ILogger<AgentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Agente de Sui iniciado.");
        await lifecycle.RunAsync(stoppingToken);
        logger.LogInformation("Agente de Sui detenido.");
    }
}
