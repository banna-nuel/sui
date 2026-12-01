using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sui.Agent.State;
using Sui.Shared.Devices;

namespace Sui.Agent.Api;

/// <summary>Lo que el agente necesita de la API.</summary>
public interface IAgentApi
{
    Task<RegisterDeviceResponse> RegisterAsync(string deviceName, CancellationToken cancellationToken);

    Task<DeviceTokenResponse> GetTokenAsync(StoredCredentials credentials, CancellationToken cancellationToken);

    Task<DeviceSelfResponse> GetSelfAsync(string accessToken, CancellationToken cancellationToken);

    Task<ClaimTokenResponse> RenewClaimTokenAsync(string accessToken, CancellationToken cancellationToken);
}

/// <summary>
/// La API respondió con error o no se pudo contactar (StatusCode nulo).
/// El mensaje nunca incluye tokens ni secretos.
/// </summary>
public sealed class AgentApiException(HttpStatusCode? statusCode, string? code, string message) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;

    public string? Code { get; } = code;

    /// <summary>Las credenciales del PC ya no sirven: se desvinculó o el secreto no coincide.</summary>
    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;

    public bool IsConflict => StatusCode == HttpStatusCode.Conflict;
}

public sealed class SuiApiClient(HttpClient http) : IAgentApi
{
    /// <summary>Igual que la API: camelCase y enums como texto.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<RegisterDeviceResponse> RegisterAsync(string deviceName, CancellationToken cancellationToken) =>
        SendAsync<RegisterDeviceResponse>(
            HttpMethod.Post, "api/devices/register", new RegisterDeviceRequest { Name = deviceName }, null, cancellationToken);

    public Task<DeviceTokenResponse> GetTokenAsync(StoredCredentials credentials, CancellationToken cancellationToken) =>
        SendAsync<DeviceTokenResponse>(
            HttpMethod.Post,
            "api/devices/token",
            new DeviceTokenRequest { DeviceId = credentials.DeviceId, DeviceSecret = credentials.DeviceSecret },
            null,
            cancellationToken);

    public Task<DeviceSelfResponse> GetSelfAsync(string accessToken, CancellationToken cancellationToken) =>
        SendAsync<DeviceSelfResponse>(HttpMethod.Get, "api/devices/self", null, accessToken, cancellationToken);

    public Task<ClaimTokenResponse> RenewClaimTokenAsync(string accessToken, CancellationToken cancellationToken) =>
        SendAsync<ClaimTokenResponse>(HttpMethod.Post, "api/devices/self/claim-token", null, accessToken, cancellationToken);

    private async Task<T> SendAsync<T>(
        HttpMethod method, string path, object? body, string? accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException error)
        {
            throw new AgentApiException(null, null, $"No se pudo contactar con la API ({error.HttpRequestError}).");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AgentApiException(null, null, "La API no respondió a tiempo.");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken)
                    ?? throw new AgentApiException(response.StatusCode, null, "La API respondió sin contenido.");
            }

            var code = await ReadErrorCodeAsync(response, cancellationToken);
            var detail = code is null ? "" : $" ({code})";
            throw new AgentApiException(response.StatusCode, code, $"La API respondió {(int)response.StatusCode}{detail}.");
        }
    }

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("code", out var code)
                && code.ValueKind == JsonValueKind.String
                    ? code.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
