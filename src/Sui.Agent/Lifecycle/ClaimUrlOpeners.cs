using System.Diagnostics;
using Sui.Agent.Configuration;

namespace Sui.Agent.Lifecycle;

/// <summary>Muestra al usuario la página para vincular este PC a su cuenta.</summary>
public interface IClaimUrlOpener
{
    void Open(string claimUrl);

    /// <summary>El PC ya se vinculó o se desvinculó: lo pendiente deja de servir.</summary>
    void Clear();
}

/// <summary>Abre el navegador predeterminado. Solo acepta direcciones http(s) seguras.</summary>
public sealed class ShellClaimUrlOpener : IClaimUrlOpener
{
    public void Open(string claimUrl)
    {
        var uri = SafeUrl.Parse(claimUrl, "La página de vinculación");
        using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    public void Clear()
    {
    }
}

/// <summary>
/// SUI_AGENT_NO_BROWSER=1 (pruebas y equipos sin navegador): escribe la página en claim-url.txt,
/// dentro de la carpeta de estado del agente, y la borra al vincular.
/// </summary>
public sealed class FileClaimUrlOpener(AgentPaths paths) : IClaimUrlOpener
{
    public void Open(string claimUrl)
    {
        var uri = SafeUrl.Parse(claimUrl, "La página de vinculación");
        Directory.CreateDirectory(paths.DataDirectory);
        var temporary = paths.ClaimUrlFile + ".tmp";
        File.WriteAllText(temporary, uri.AbsoluteUri);
        File.Move(temporary, paths.ClaimUrlFile, overwrite: true);
    }

    public void Clear()
    {
        try
        {
            File.Delete(paths.ClaimUrlFile);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // No es grave: el token que contiene ya no sirve.
        }
    }
}
