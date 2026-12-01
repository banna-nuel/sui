using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sui.Agent.Api;
using Sui.Agent.Configuration;
using Sui.Agent.Lifecycle;
using Sui.Agent.Realtime;
using Sui.Agent.State;
using Sui.Agent.Tests.TestSupport;
using Sui.Shared.Auth;
using Sui.Shared.Devices;

namespace Sui.Agent.Tests;

/// <summary>El agente real (HTTP, SignalR y DPAPI) contra la API completa en memoria.</summary>
public class AgentIntegrationTests : IAsyncLifetime
{
    private readonly AgentApiFactory _factory = new();
    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private HttpClient _http = null!;

    public ValueTask InitializeAsync()
    {
        _http = _factory.CreateClient();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _factory.DisposeAsync();
        _folder.Dispose();
    }

    [Fact]
    public async Task RealAgent_GetsClaimed_GoesOnline_FollowsPause_AndStartsOverWhenRemoved()
    {
        var api = new SuiApiClient(_http);
        var store = new AgentStateStore(_folder.Paths, new DpapiSecretProtector(), NullLogger<AgentStateStore>.Instance);
        var opener = new RecordingClaimUrlOpener();
        var logger = new ListLogger<AgentLifecycle>();
        var channels = new SignalRPresenceChannelFactory(new ApiEndpoint(_factory.Server.BaseAddress), options =>
        {
            options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        });
        var lifecycle = new AgentLifecycle(
            api,
            new DeviceTokenSource(api, TimeProvider.System),
            store,
            channels,
            opener,
            new QuickDelay(),
            new JitterSource(() => 0.5),
            TimeProvider.System,
            Options.Create(new AgentOptions { ApiBaseUrl = "http://localhost", DeviceName = "PC de integración" }),
            logger);
        var run = lifecycle.RunAsync(_stop.Token);

        await Eventually.TrueAsync(() => opener.Opened.Count == 1, "página de vinculación");
        var user = await LoginWebUserAsync();
        await SendAsync(HttpMethod.Post, "api/devices/claim", user, new ClaimDeviceRequest { ClaimToken = ClaimTokenOf(opener.Opened[0]) });

        await Eventually.TrueAsync(() => lifecycle.Phase == AgentPhase.Online, "agente en línea");
        var deviceId = store.Load()!.DeviceId;
        await Eventually.TrueAsync(async () => await IsOnlineAsync(user), "PC en línea en la web");

        await SendAsync(HttpMethod.Post, $"api/devices/{deviceId}/pause", user);
        await Eventually.TrueAsync(() => logger.Messages.Any(m => m.Contains("Agente en pausa")), "pausa en el log");

        await SendAsync(HttpMethod.Delete, $"api/devices/{deviceId}", user);
        await Eventually.TrueAsync(() => opener.Opened.Count == 2, "registro nuevo tras desvincular");
        Assert.NotEqual(deviceId, store.Load()!.DeviceId);
        Assert.Equal(AgentPhase.WaitingClaim, lifecycle.Phase);

        await _stop.CancelAsync();
        await run;
        Assert.Equal(AgentPhase.Stopped, lifecycle.Phase);
    }

    private static string ClaimTokenOf(string claimUrl)
    {
        var query = new Uri(claimUrl).Query;
        Assert.StartsWith("?d=", query);
        return Uri.UnescapeDataString(query["?d=".Length..]);
    }

    private async Task<string> LoginWebUserAsync()
    {
        var email = $"agente-{Guid.NewGuid():N}@sui.test";
        const string password = "contrasena-de-prueba-123";
        (await _http.PostAsJsonAsync("api/auth/register", new RegisterRequest { Email = email, Password = password }, SuiApiClient.Json))
            .EnsureSuccessStatusCode();
        var login = await _http.PostAsJsonAsync(
            "api/auth/login", new LoginRequest { Email = email, Password = password, Client = ClientType.Web }, SuiApiClient.Json);
        login.EnsureSuccessStatusCode();
        return (await login.Content.ReadFromJsonAsync<AuthResponse>(SuiApiClient.Json))!.AccessToken;
    }

    private async Task<bool> IsOnlineAsync(string accessToken)
    {
        using var response = await SendAsync(HttpMethod.Get, "api/devices", accessToken);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray().Any(overview => overview.GetProperty("device").GetProperty("isOnline").GetBoolean());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string accessToken, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: SuiApiClient.Json);
        }

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response;
    }
}
