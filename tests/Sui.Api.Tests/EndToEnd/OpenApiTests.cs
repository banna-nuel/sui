using System.Net;
using System.Text.Json;
using Sui.Api.Tests.TestSupport;

namespace Sui.Api.Tests.EndToEnd;

/// <summary>En desarrollo, Swagger responde y lista los endpoints de autenticación, PCs y emparejamiento.</summary>
public class OpenApiTests(DevelopmentSuiApiFactory factory) : IClassFixture<DevelopmentSuiApiFactory>
{
    [Fact]
    public async Task OpenApiDocument_ListsAuthDeviceAndPairingEndpoints()
    {
        var json = await factory.CreateClient().GetStringAsync("/openapi/v1.json");

        using var document = JsonDocument.Parse(json);
        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();

        string[] expected =
        [
            "/api/auth/register",
            "/api/auth/login",
            "/api/auth/refresh",
            "/api/auth/logout",
            "/api/devices/register",
            "/api/devices/token",
            "/api/devices/claim",
            "/api/pairing/sessions",
            "/api/pairing/redeem",
            "/api/pairing/links/{linkId}/revoke",
            "/api/pairing/status",
            "/api/pairing/disconnect-all",
            "/api/auth/me",
            "/api/devices",
            "/api/devices/claim-info",
            "/api/devices/{deviceId}/pause",
            "/api/devices/{deviceId}/resume",
            "/api/activity",
            "/api/devices/self",
            "/api/devices/self/claim-token",
            "/api/devices/{deviceId}",
        ];

        Assert.All(expected, path => Assert.Contains(path, paths));
    }

    [Fact]
    public async Task SwaggerUi_Responds()
    {
        var response = await factory.CreateClient().GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
