using Sui.Agent;
using Sui.Agent.Configuration;
using Sui.Agent.Hosting;

var paths = AgentPaths.FromEnvironment();
using var host = AgentHost.Build(args, paths);
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Sui.Agent");

// Se toma y se libera en este mismo hilo (host.Run bloquea hasta el cierre).
using var instance = SingleInstanceGuard.Acquire(paths.DataDirectory);
if (!instance.IsFirstInstance)
{
    logger.LogWarning("Ya hay un agente de Sui en ejecución para este usuario; esta copia se cierra.");
    return 0;
}

try
{
    host.Services.GetRequiredService<ApiEndpoint>();
}
catch (AgentConfigurationException error)
{
    logger.LogCritical("Configuración inválida: {Reason}", error.Message);
    return 1;
}

host.Run();
return 0;
