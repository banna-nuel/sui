using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Sui.Agent.Configuration;
using Sui.Shared.Devices;
using Sui.Shared.Realtime;

namespace Sui.Agent.Realtime;

/// <summary>Una conexión al hub de presencia. Se crea una nueva en cada intento.</summary>
public interface IPresenceChannel : IAsyncDisposable
{
    /// <summary>El PC se pausó o se reanudó desde la web.</summary>
    event Action<DeviceStatus>? StatusChanged;

    /// <summary>El PC se desvinculó desde la web.</summary>
    event Action? Removed;

    /// <summary>La conexión se cerró (red caída, servidor reiniciado...).</summary>
    event Action? Closed;

    /// <summary>
    /// true si el servidor aceptó la conexión; false si la rechazó (PC sin vincular o desvinculado).
    /// Lanza una excepción si no se pudo contactar con el servidor.
    /// </summary>
    Task<bool> ConnectAsync(Func<Task<string>> accessToken, CancellationToken cancellationToken);
}

public interface IPresenceChannelFactory
{
    IPresenceChannel Create();
}

public sealed class SignalRPresenceChannelFactory(ApiEndpoint endpoint, Action<HttpConnectionOptions>? configure = null)
    : IPresenceChannelFactory
{
    public IPresenceChannel Create() => new SignalRPresenceChannel(endpoint.HubUri, configure);
}

/// <summary>
/// Conexión saliente del agente al hub. La reconexión no la hace SignalR sino la máquina de estados,
/// que decide la espera y vuelve a comprobar las credenciales en cada intento.
/// </summary>
public sealed class SignalRPresenceChannel : IPresenceChannel
{
    private readonly HubConnection _connection;
    private Func<Task<string>>? _accessToken;

    public SignalRPresenceChannel(Uri hubUri, Action<HttpConnectionOptions>? configure)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUri, options =>
            {
                // El token va en la cabecera Authorization, nunca en la URL.
                options.AccessTokenProvider = async () => _accessToken is null ? null : await _accessToken();
                configure?.Invoke(options);
            })
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        _connection.On<DeviceStatusEvent>(
            nameof(IPresenceClient.DeviceStatusChanged), change => StatusChanged?.Invoke(change.Status));
        _connection.On<DeviceRemovedEvent>(nameof(IPresenceClient.DeviceRemoved), _ => Removed?.Invoke());
        _connection.Closed += _ =>
        {
            Closed?.Invoke();
            return Task.CompletedTask;
        };
    }

    public event Action<DeviceStatus>? StatusChanged;

    public event Action? Removed;

    public event Action? Closed;

    public async Task<bool> ConnectAsync(Func<Task<string>> accessToken, CancellationToken cancellationToken)
    {
        _accessToken = accessToken;
        await _connection.StartAsync(cancellationToken);

        // El servidor termina OnConnectedAsync (donde acepta o rechaza al PC) antes de atender
        // cualquier invocación. Invocar un método inexistente: si responde con su error, la
        // conexión quedó aceptada; si la conexión se cae, el servidor la rechazó.
        try
        {
            await _connection.InvokeAsync("__ready__", cancellationToken);
            return true;
        }
        catch (HubException)
        {
            return true;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
