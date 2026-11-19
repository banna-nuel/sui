namespace Sui.Agent;

/// <summary>
/// Construye el host del agente. Está separado de Program.cs para poder probarlo.
/// </summary>
public static class AgentHost
{
    public const string WindowsServiceName = "Sui Agent";

    public static IHost Build(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Soporta los dos modos de ejecución:
        // - Como servicio de Windows: esta llamada lo integra con el administrador de servicios.
        // - Como proceso normal (modo previsto para la v1, oculto en la sesión del usuario):
        //   la llamada no hace nada.
        // Ver docs/ARQUITECTURA.md, sección "Agente del PC".
        builder.Services.AddWindowsService(options => options.ServiceName = WindowsServiceName);

        builder.Services.AddHostedService<AgentWorker>();

        return builder.Build();
    }
}
