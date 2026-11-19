using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sui.Shared.Auth;
using Sui.Shared.Devices;

namespace Sui.Api.Tests.TestSupport;

/// <summary>Atajos para llamar a la API desde las pruebas de integración.</summary>
public sealed class TestApi(HttpClient client)
{
    public const string Password = "contrasena-de-prueba-123";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@sui.test";

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null, string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return SendAsync(request, accessToken);
    }

    public Task<HttpResponseMessage> GetAsync(string url, string? accessToken = null) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Get, url), accessToken);

    /// <summary>Lee el cuerpo como <typeparamref name="T"/>. Si la respuesta falló, la prueba falla mostrando el cuerpo.</summary>
    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Respuesta {(int)response.StatusCode}: {body}");
        }

        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    /// <summary>Lee la propiedad "code" de un ProblemDetails.</summary>
    public static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    public async Task<UserDto> RegisterAsync(string email) =>
        await ReadAsync<UserDto>(await PostAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = Password }));

    public async Task<AuthResponse> LoginAsync(string email, ClientType client) =>
        await ReadAsync<AuthResponse>(await PostAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = Password, Client = client }));

    public async Task<AuthResponse> RegisterAndLoginAsync(string email, ClientType client)
    {
        await RegisterAsync(email);
        return await LoginAsync(email, client);
    }

    /// <summary>Simula al agente registrándose y al usuario pulsando "Vincular este PC" en la web.</summary>
    public async Task<(RegisterDeviceResponse Registration, DeviceDto Device)> RegisterAndClaimDeviceAsync(
        string webAccessToken, string name = "PC de pruebas")
    {
        var registration = await ReadAsync<RegisterDeviceResponse>(await PostAsync(
            "/api/devices/register", new RegisterDeviceRequest { Name = name }));

        var device = await ReadAsync<DeviceDto>(await PostAsync(
            "/api/devices/claim", new ClaimDeviceRequest { ClaimToken = registration.ClaimToken }, webAccessToken));

        return (registration, device);
    }

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string? accessToken)
    {
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }
}
