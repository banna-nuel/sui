using System.Net;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Errors;
using Sui.Shared.Pairing;

namespace Sui.Api.Tests.EndToEnd;

/// <summary>Flujos completos contra la API real en memoria (HTTP y SignalR).</summary>
public class PairingFlowTests(SuiApiFactory factory) : IClassFixture<SuiApiFactory>
{
    private readonly TestApi _api = new(factory.CreateClient());

    [Fact]
    public async Task Register_Login_GenerateCode_Redeem_LinksThePhoneWithThePc()
    {
        // 1. La persona se registra e inicia sesión en la web.
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);

        // 2. El agente del PC se registra y la persona lo vincula desde la web.
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        Assert.Equal(DeviceStatus.Active, device.Status);

        // 3. La web pide un código de emparejamiento.
        var sessionResponse = await factory.WhileDeviceOnlineAsync(device.Id, () => _api.PostAsync(
            "/api/pairing/sessions", new CreatePairingSessionRequest { DeviceId = device.Id }, web.AccessToken));
        Assert.Equal(HttpStatusCode.Created, sessionResponse.StatusCode);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(sessionResponse);

        // 4. El celular inicia sesión con la misma cuenta y canjea el código.
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        var link = await TestApi.ReadAsync<LinkDto>(await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken));
        Assert.Equal(LinkStatus.Active, link.Status);
        Assert.Equal(device.Id, link.DeviceId);

        // 5. Los dos lados ven el enlace.
        var mobileStatus = await TestApi.ReadAsync<PairingStatusResponse>(
            await _api.GetAsync("/api/pairing/status", mobile.AccessToken));
        Assert.Equal(link.Id, mobileStatus.CurrentSessionLink?.Id);

        var webStatus = await TestApi.ReadAsync<PairingStatusResponse>(
            await _api.GetAsync("/api/pairing/status", web.AccessToken));
        var overview = Assert.Single(webStatus.Devices);
        Assert.Equal(link.Id, overview.ActiveLink?.Id);
        Assert.Null(overview.PendingPairing);

        // 6. El código es de un solo uso.
        var secondTry = await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, secondTry.StatusCode);
        Assert.Equal(ErrorCodes.PairingInvalidCode, await TestApi.ReadErrorCodeAsync(secondTry));
    }

    [Fact]
    public async Task PresenceHub_ShowsPcOnline_PhoneConnected_AndDisconnection_InRealTime()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);
        var (registration, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(await factory.WhileDeviceOnlineAsync(device.Id, () => _api.PostAsync(
            "/api/pairing/sessions", new CreatePairingSessionRequest { DeviceId = device.Id }, web.AccessToken)));
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        var link = await TestApi.ReadAsync<LinkDto>(await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken));

        await using var webHub = await HubTestClient.ConnectAsync(factory, web.AccessToken);

        // El agente obtiene su token y se conecta: la web ve "PC en línea".
        var deviceToken = await TestApi.ReadAsync<DeviceTokenResponse>(await _api.PostAsync(
            "/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = registration.DeviceSecret }));
        await using var deviceHub = await HubTestClient.ConnectAsync(factory, deviceToken.AccessToken);
        await webHub.DeviceEvents.WaitForAsync(e => e.DeviceId == device.Id && e.IsOnline);

        // El celular se conecta: la web y el PC ven "Celular conectado".
        await using var mobileHub = await HubTestClient.ConnectAsync(factory, mobile.AccessToken);
        await webHub.LinkEvents.WaitForAsync(e => e.LinkId == link.Id && e.MobileConnected);
        await deviceHub.LinkEvents.WaitForAsync(e => e.LinkId == link.Id && e.MobileConnected);

        // La web pulsa "Desconectar": el celular y el PC lo ven al instante.
        var revoked = await TestApi.ReadAsync<LinkDto>(await _api.PostAsync(
            $"/api/pairing/links/{link.Id}/revoke", accessToken: web.AccessToken));
        Assert.Equal(LinkStatus.Revoked, revoked.Status);
        await mobileHub.LinkEvents.WaitForAsync(e => e.LinkId == link.Id && e.Status == LinkStatus.Revoked);
        await deviceHub.LinkEvents.WaitForAsync(e => e.LinkId == link.Id && e.Status == LinkStatus.Revoked);

        // El agente se desconecta: la web ve "sin conexión".
        await deviceHub.StopAsync();
        await webHub.DeviceEvents.WaitForAsync(e => e.DeviceId == device.Id && !e.IsOnline);
    }

    [Fact]
    public async Task Logout_OfThePhone_RevokesItsLink()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(await factory.WhileDeviceOnlineAsync(device.Id, () => _api.PostAsync(
            "/api/pairing/sessions", new CreatePairingSessionRequest { DeviceId = device.Id }, web.AccessToken)));
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        await TestApi.ReadAsync<LinkDto>(await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken));

        await _api.PostAsync("/api/auth/logout", new LogoutRequest { RefreshToken = mobile.RefreshToken });

        var webStatus = await TestApi.ReadAsync<PairingStatusResponse>(
            await _api.GetAsync("/api/pairing/status", web.AccessToken));
        Assert.Null(Assert.Single(webStatus.Devices).ActiveLink);
    }

    [Fact]
    public async Task CreatingACode_NeedsTheAgentConnected()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        var (registration, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var request = new CreatePairingSessionRequest { DeviceId = device.Id };

        var offline = await _api.PostAsync("/api/pairing/sessions", request, web.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, offline.StatusCode);
        Assert.Equal(ErrorCodes.DeviceOffline, await TestApi.ReadErrorCodeAsync(offline));

        var token = await TestApi.ReadAsync<DeviceTokenResponse>(await _api.PostAsync("/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = registration.DeviceSecret }));
        await using var pc = await HubTestClient.ConnectAsync(factory, token.AccessToken);
        Assert.Equal(HttpStatusCode.Created, (await _api.PostAsync("/api/pairing/sessions", request, web.AccessToken)).StatusCode);

        // Al cerrar el agente, el PC vuelve a quedar sin conexión y no se pueden pedir más códigos.
        await pc.StopAsync();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        HttpStatusCode status;
        while (true)
        {
            status = (await _api.PostAsync("/api/pairing/sessions", request, web.AccessToken)).StatusCode;
            if (status == HttpStatusCode.Conflict || DateTime.UtcNow > deadline)
            {
                break;
            }

            await Task.Delay(100);
        }

        Assert.Equal(HttpStatusCode.Conflict, status);
    }
}
