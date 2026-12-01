using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sui.Agent.Configuration;

namespace Sui.Agent.State;

/// <summary>Identidad del PC ante la API. El secreto solo vive en memoria y cifrado en disco.</summary>
public sealed record StoredCredentials(Guid DeviceId, string DeviceSecret)
{
    // Que el secreto nunca termine en un log por accidente.
    public override string ToString() => $"StoredCredentials {{ DeviceId = {DeviceId} }}";
}

/// <summary>Cifra y descifra el secreto del PC.</summary>
public interface ISecretProtector
{
    byte[] Protect(byte[] data);

    byte[] Unprotect(byte[] data);
}

/// <summary>DPAPI con alcance de usuario: solo este usuario de Windows en este equipo puede descifrarlo.</summary>
public sealed class DpapiSecretProtector : ISecretProtector
{
    private static readonly byte[] Entropy = "Sui.Agent.DeviceSecret.v1"u8.ToArray();

    public byte[] Protect(byte[] data) => ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);

    public byte[] Unprotect(byte[] data) => ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
}

/// <summary>
/// Guarda la identidad del PC en state.json: { version, deviceId, protectedSecret }.
/// La escritura es atómica (archivo temporal y reemplazo). Un archivo dañado o que ya no se puede
/// descifrar se borra y el agente vuelve a registrarse: es lo único seguro que puede hacer.
/// </summary>
public sealed class AgentStateStore(AgentPaths paths, ISecretProtector protector, ILogger<AgentStateStore> logger)
{
    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public StoredCredentials? Load()
    {
        if (!File.Exists(paths.StateFile))
        {
            return null;
        }

        try
        {
            var file = JsonSerializer.Deserialize<StateFile>(File.ReadAllText(paths.StateFile), Json);
            if (file is null || file.Version != CurrentVersion || file.DeviceId == Guid.Empty || string.IsNullOrEmpty(file.ProtectedSecret))
            {
                throw new InvalidDataException("Formato desconocido.");
            }

            var secret = protector.Unprotect(Convert.FromBase64String(file.ProtectedSecret));
            return new StoredCredentials(file.DeviceId, Encoding.UTF8.GetString(secret));
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidDataException or CryptographicException)
        {
            logger.LogWarning("El estado guardado del agente no se pudo leer ({Reason}); se registrará el PC de nuevo.", error.GetType().Name);
            Delete();
            return null;
        }
    }

    public void Save(StoredCredentials credentials)
    {
        Directory.CreateDirectory(paths.DataDirectory);
        var file = new StateFile(
            CurrentVersion,
            credentials.DeviceId,
            Convert.ToBase64String(protector.Protect(Encoding.UTF8.GetBytes(credentials.DeviceSecret))));

        var temporary = paths.StateFile + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, file, Json);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporary, paths.StateFile, overwrite: true);
    }

    public void Delete()
    {
        TryDelete(paths.StateFile);
        TryDelete(paths.StateFile + ".tmp");
    }

    private void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("No se pudo borrar {File}: {Reason}", Path.GetFileName(file), error.GetType().Name);
        }
    }

    private sealed record StateFile(int Version, Guid DeviceId, string ProtectedSecret);
}
