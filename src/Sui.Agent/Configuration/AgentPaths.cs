namespace Sui.Agent.Configuration;

/// <summary>
/// Carpetas del agente. Por defecto %LOCALAPPDATA%\Sui\agent (estado) y %LOCALAPPDATA%\Sui\logs.
/// SUI_AGENT_DATA_DIR cambia la carpeta de estado y los logs pasan a su subcarpeta "logs"
/// (lo usan las pruebas para no tocar el estado real del usuario).
/// </summary>
public sealed record AgentPaths(string DataDirectory, string LogDirectory)
{
    public const string DataDirectoryVariable = "SUI_AGENT_DATA_DIR";

    public string StateFile => Path.Combine(DataDirectory, "state.json");

    /// <summary>Solo con SUI_AGENT_NO_BROWSER=1: la página de vinculación se escribe aquí en vez de abrirse.</summary>
    public string ClaimUrlFile => Path.Combine(DataDirectory, "claim-url.txt");

    public static AgentPaths FromEnvironment()
    {
        var custom = Environment.GetEnvironmentVariable(DataDirectoryVariable);
        if (!string.IsNullOrWhiteSpace(custom))
        {
            var full = Path.GetFullPath(custom);
            return new AgentPaths(full, Path.Combine(full, "logs"));
        }

        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sui");
        return new AgentPaths(Path.Combine(root, "agent"), Path.Combine(root, "logs"));
    }
}
