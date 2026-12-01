using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Sui.Shared.Realtime;

namespace Sui.Api.Tests.TestSupport;

/// <summary>
/// Cliente de SignalR para pruebas: se conecta al hub de presencia de la API en memoria
/// y guarda los eventos que recibe para poder esperarlos.
/// </summary>
public sealed class HubTestClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    private HubTestClient(HubConnection connection)
    {
        _connection = connection;
        _connection.On<DevicePresenceEvent>(nameof(IPresenceClient.DevicePresenceChanged), DeviceEvents.Add);
        _connection.On<LinkStatusEvent>(nameof(IPresenceClient.LinkStatusChanged), LinkEvents.Add);
        _connection.On<DeviceStatusEvent>(nameof(IPresenceClient.DeviceStatusChanged), StatusEvents.Add);
        _connection.On<DeviceRemovedEvent>(nameof(IPresenceClient.DeviceRemoved), RemovedEvents.Add);
    }

    public EventInbox<DeviceRemovedEvent> RemovedEvents { get; } = new();

    public EventInbox<DeviceStatusEvent> StatusEvents { get; } = new();

    public EventInbox<DevicePresenceEvent> DeviceEvents { get; } = new();

    public EventInbox<LinkStatusEvent> LinkEvents { get; } = new();

    public static async Task<HubTestClient> ConnectAsync(SuiApiFactory factory, string accessToken)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/presence"), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
            })
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        var client = new HubTestClient(connection);
        await connection.StartAsync();
        await client.WaitUntilServerIsReadyAsync();

        return client;
    }

    public Task StopAsync() => _connection.StopAsync();

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    /// <summary>
    /// El servidor termina OnConnectedAsync (unirse a grupos, avisar presencia) antes de atender
    /// cualquier invocación del cliente. Invocar un método inexistente y recibir su error
    /// garantiza que la conexión ya quedó registrada en el servidor.
    /// </summary>
    private async Task WaitUntilServerIsReadyAsync()
    {
        try
        {
            await _connection.InvokeAsync("__ready__");
        }
        catch (HubException)
        {
            // Esperado: el método no existe.
        }
    }
}

/// <summary>Bandeja de eventos recibidos: permite esperar uno concreto con un tiempo límite.</summary>
public sealed class EventInbox<T>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Channel<T> _events = Channel.CreateUnbounded<T>();

    public void Add(T item) => _events.Writer.TryWrite(item);

    public async Task<T> WaitForAsync(Func<T, bool> match)
    {
        using var timeout = new CancellationTokenSource(Timeout);

        while (true)
        {
            var item = await _events.Reader.ReadAsync(timeout.Token);
            if (match(item))
            {
                return item;
            }
        }
    }
}
