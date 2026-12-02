using System.Net;
using System.Net.Http.Headers;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Activity;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Errors;
using Sui.Shared.Pairing;

namespace Sui.Api.Tests.EndToEnd;

/// <summary>Lo que necesita el agente real: estado propio, renovar vinculación, desvincular y refresh concurrente.</summary>
public class AgentEndpointsTests(SuiApiFactory factory) : IClassFixture<SuiApiFactory>
{
    private readonly TestApi _api = new(factory.CreateClient());

    [Fact]
    public async Task Self_ReportsWhetherThePcIsClaimed_WithoutAccountData()
    {
        var registration = await RegisterPcAsync();
        var deviceToken = await DeviceTokenAsync(registration);

        var before = await TestApi.ReadAsync<DeviceSelfResponse>(await _api.GetAsync("/api/devices/self", deviceToken));
        Assert.False(before.IsClaimed);
        Assert.Equal(DeviceStatus.Unclaimed, before.Status);
        Assert.Equal(ClaimTokenState.Pending, before.ClaimToken);

        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        await _api.PostAsync("/api/devices/claim", new ClaimDeviceRequest { ClaimToken = registration.ClaimToken }, web.AccessToken);

        var after = await TestApi.ReadAsync<DeviceSelfResponse>(await _api.GetAsync("/api/devices/self", deviceToken));
        Assert.True(after.IsClaimed);
        Assert.Equal(DeviceStatus.Active, after.Status);
        Assert.Equal(ClaimTokenState.None, after.ClaimToken);
        Assert.Null(after.ClaimTokenExpiresAt);
        Assert.DoesNotContain("@", await (await _api.GetAsync("/api/devices/self", deviceToken)).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Self_WithAUserTokenIsForbidden_AndWithoutTokenUnauthorized()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/devices/self", web.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.GetAsync("/api/devices/self")).StatusCode);
    }

    [Fact]
    public async Task Token_WithAnInvalidSecret_Returns401()
    {
        var registration = await RegisterPcAsync();

        var response = await _api.PostAsync("/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = "secreto-falso" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ErrorCodes.DeviceInvalidCredentials, await TestApi.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task RenewClaimToken_InvalidatesTheOldOne_AndFailsOnceClaimed()
    {
        var registration = await RegisterPcAsync();
        var deviceToken = await DeviceTokenAsync(registration);
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        var renewed = await TestApi.ReadAsync<ClaimTokenResponse>(await _api.PostAsync("/api/devices/self/claim-token", accessToken: deviceToken));
        Assert.EndsWith(renewed.ClaimToken, renewed.ClaimUrl);

        var old = await _api.GetAsync($"/api/devices/claim-info?d={registration.ClaimToken}", web.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);

        var claim = await _api.PostAsync("/api/devices/claim", new ClaimDeviceRequest { ClaimToken = renewed.ClaimToken }, web.AccessToken);
        Assert.Equal(HttpStatusCode.OK, claim.StatusCode);

        var again = await _api.PostAsync("/api/devices/self/claim-token", accessToken: deviceToken);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(ErrorCodes.DeviceAlreadyClaimed, await TestApi.ReadErrorCodeAsync(again));
    }

    [Fact]
    public async Task Remove_UnlinksEverything_TellsThePc_AndItsCredentialsStopWorking()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);
        var registration = await RegisterPcAsync();
        await _api.PostAsync("/api/devices/claim", new ClaimDeviceRequest { ClaimToken = registration.ClaimToken }, web.AccessToken);
        var deviceToken = await DeviceTokenAsync(registration);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(await factory.WhileDeviceOnlineAsync(registration.DeviceId, () => _api.PostAsync(
            "/api/pairing/sessions", new CreatePairingSessionRequest { DeviceId = registration.DeviceId }, web.AccessToken)));
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        await _api.PostAsync("/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken);

        await using var deviceHub = await HubTestClient.ConnectAsync(factory, deviceToken);
        var stranger = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(registration.DeviceId, stranger.AccessToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(registration.DeviceId, web.AccessToken)).StatusCode);

        await deviceHub.RemovedEvents.WaitForAsync(e => e.DeviceId == registration.DeviceId);
        await deviceHub.LinkEvents.WaitForAsync(e => e.DeviceId == registration.DeviceId && e.Status == LinkStatus.Revoked);
        Assert.Empty(await TestApi.ReadAsync<List<DeviceOverviewDto>>(await _api.GetAsync("/api/devices", web.AccessToken)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.GetAsync("/api/devices/self", deviceToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.PostAsync("/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = registration.DeviceSecret })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(registration.DeviceId, web.AccessToken)).StatusCode);

        var activity = await TestApi.ReadAsync<ActivityPageResponse>(await _api.GetAsync("/api/activity", web.AccessToken));
        Assert.Contains(activity.Items, item => item.Text == "PC desvinculado");
    }

    [Fact]
    public async Task TwoSimultaneousRefreshes_LeaveExactlyOneValidToken_AndTheSessionAlive()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);
        var login = await _api.LoginAsync(email, ClientType.Mobile);

        var responses = await Task.WhenAll(
            _api.PostAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = login.RefreshToken }),
            _api.PostAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = login.RefreshToken }));

        var issued = new List<string>();
        foreach (var response in responses.Where(r => r.IsSuccessStatusCode))
        {
            issued.Add((await TestApi.ReadAsync<AuthResponse>(response)).RefreshToken!);
        }

        Assert.NotEmpty(issued);
        var stillValid = 0;
        foreach (var token in issued)
        {
            var check = await _api.PostAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = token });
            if (check.IsSuccessStatusCode)
            {
                stillValid++;
            }
        }

        Assert.Equal(1, stillValid);
    }

    private async Task<RegisterDeviceResponse> RegisterPcAsync() =>
        await TestApi.ReadAsync<RegisterDeviceResponse>(await _api.PostAsync(
            "/api/devices/register", new RegisterDeviceRequest { Name = "PC del agente" }));

    private async Task<string> DeviceTokenAsync(RegisterDeviceResponse registration) =>
        (await TestApi.ReadAsync<DeviceTokenResponse>(await _api.PostAsync("/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = registration.DeviceSecret }))).AccessToken;

    private Task<HttpResponseMessage> DeleteAsync(Guid deviceId, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/devices/{deviceId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return factory.CreateClient().SendAsync(request);
    }
}
