using Sui.Agent.State;
using Sui.Shared.Devices;

namespace Sui.Agent.Api;

/// <summary>
/// Token de acceso del PC (dura minutos). Se reutiliza mientras le queden más de 2 minutos y se
/// pide uno nuevo antes de que venza. Solo vive en memoria.
/// </summary>
public sealed class DeviceTokenSource(IAgentApi api, TimeProvider time)
{
    private static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromMinutes(2);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DeviceTokenResponse? _current;
    private Guid _deviceId;

    public async Task<string> GetAsync(StoredCredentials credentials, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_current is not null
                && _deviceId == credentials.DeviceId
                && _current.ExpiresAt - time.GetUtcNow().UtcDateTime > RenewBeforeExpiry)
            {
                return _current.AccessToken;
            }

            _current = await api.GetTokenAsync(credentials, cancellationToken);
            _deviceId = credentials.DeviceId;
            return _current.AccessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Forget() => _current = null;
}
