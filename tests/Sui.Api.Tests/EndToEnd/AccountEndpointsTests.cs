using System.Net;
using System.Text.Json;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Activity;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Errors;
using Sui.Shared.Pairing;

namespace Sui.Api.Tests.EndToEnd;

/// <summary>Endpoints de la Fase 2: /me, lista de PCs, claim-info, pausa, desconectar todo y actividad.</summary>
public class AccountEndpointsTests(SuiApiFactory factory) : IClassFixture<SuiApiFactory>
{
    private readonly TestApi _api = new(factory.CreateClient());

    // --- /api/auth/me ---

    [Fact]
    public async Task Me_ReturnsTheEmailAndTheSession()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);

        var me = await TestApi.ReadAsync<MeResponse>(await _api.GetAsync("/api/auth/me", web.AccessToken));

        Assert.Equal(email, me.User.Email);
        Assert.Equal(web.SessionId, me.SessionId);
        Assert.Equal(ClientType.Web, me.Client);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _api.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // --- GET /api/devices ---

    [Fact]
    public async Task Devices_ListsOnlyTheAccountsPcs_WithTheActiveLink()
    {
        var (web, device, link) = await CreateAccountWithLinkedPhoneAsync();
        var stranger = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        var mine = await ListDevicesAsync(web.AccessToken);
        var theirs = await ListDevicesAsync(stranger.AccessToken);

        var overview = Assert.Single(mine);
        Assert.Equal(device.Id, overview.Device.Id);
        Assert.Equal(DeviceStatus.Active, overview.Device.Status);
        Assert.False(overview.Device.IsOnline);
        Assert.Equal(link.Id, overview.ActiveLink?.Id);
        Assert.Empty(theirs);
    }

    // --- GET /api/devices/claim-info ---

    [Fact]
    public async Task ClaimInfo_ShowsThePcName_WithoutConsumingTheToken()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        var registration = await TestApi.ReadAsync<RegisterDeviceResponse>(await _api.PostAsync(
            "/api/devices/register", new RegisterDeviceRequest { Name = "Escritorio de casa" }));

        var info = await TestApi.ReadAsync<ClaimInfoResponse>(await _api.GetAsync(
            $"/api/devices/claim-info?d={registration.ClaimToken}", web.AccessToken));
        Assert.Equal("Escritorio de casa", info.DeviceName);

        // El token sigue sirviendo para vincular.
        var claim = await _api.PostAsync(
            "/api/devices/claim", new ClaimDeviceRequest { ClaimToken = registration.ClaimToken }, web.AccessToken);
        Assert.Equal(HttpStatusCode.OK, claim.StatusCode);

        // Una vez usado, claim-info y claim dicen "ya usado".
        var infoAgain = await _api.GetAsync($"/api/devices/claim-info?d={registration.ClaimToken}", web.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, infoAgain.StatusCode);
        Assert.Equal(ErrorCodes.DeviceAlreadyClaimed, await TestApi.ReadErrorCodeAsync(infoAgain));

        var claimAgain = await _api.PostAsync(
            "/api/devices/claim", new ClaimDeviceRequest { ClaimToken = registration.ClaimToken }, web.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, claimAgain.StatusCode);
        Assert.Equal(ErrorCodes.DeviceAlreadyClaimed, await TestApi.ReadErrorCodeAsync(claimAgain));
    }

    [Fact]
    public async Task ClaimInfo_UnknownToken_Returns400_AndWithoutSession401()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        var unknown = await _api.GetAsync("/api/devices/claim-info?d=no-existe", web.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(ErrorCodes.DeviceInvalidClaimToken, await TestApi.ReadErrorCodeAsync(unknown));

        var anonymous = await _api.GetAsync("/api/devices/claim-info?d=no-existe");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    // --- Pausa y reanudación ---

    [Fact]
    public async Task Pause_BlocksNewCodes_AndResumeAllowsThemAgain()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);

        var paused = await TestApi.ReadAsync<DeviceDto>(
            await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken));
        Assert.Equal(DeviceStatus.Paused, paused.Status);

        // Idempotente.
        var pausedAgain = await TestApi.ReadAsync<DeviceDto>(
            await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken));
        Assert.Equal(DeviceStatus.Paused, pausedAgain.Status);

        var blocked = await CreateCodeAsync(web.AccessToken, device.Id);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(ErrorCodes.DevicePaused, await TestApi.ReadErrorCodeAsync(blocked));

        var resumed = await TestApi.ReadAsync<DeviceDto>(
            await _api.PostAsync($"/api/devices/{device.Id}/resume", accessToken: web.AccessToken));
        Assert.Equal(DeviceStatus.Active, resumed.Status);
        Assert.Equal(HttpStatusCode.Created, (await CreateCodeAsync(web.AccessToken, device.Id)).StatusCode);
    }

    [Fact]
    public async Task Pause_InvalidatesTheCodeThatWasPending()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(await CreateCodeAsync(web.AccessToken, device.Id));

        await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken);
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        var redeem = await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, redeem.StatusCode);
        Assert.Null(Assert.Single(await ListDevicesAsync(web.AccessToken)).PendingPairing);
    }

    [Fact]
    public async Task Pause_KeepsTheActiveLink()
    {
        var (web, device, link) = await CreateAccountWithLinkedPhoneAsync();

        await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken);

        Assert.Equal(link.Id, Assert.Single(await ListDevicesAsync(web.AccessToken)).ActiveLink?.Id);
    }

    [Fact]
    public async Task Pause_ThePcOfAnotherAccount_Returns404()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var stranger = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        var pause = await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: stranger.AccessToken);
        var resume = await _api.PostAsync($"/api/devices/{device.Id}/resume", accessToken: stranger.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, pause.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, resume.StatusCode);
        Assert.Equal(DeviceStatus.Active, Assert.Single(await ListDevicesAsync(web.AccessToken)).Device.Status);
    }

    [Fact]
    public async Task Pause_IsBroadcastToTheWebAndToThePc()
    {
        var web = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);
        var (registration, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var deviceToken = await TestApi.ReadAsync<DeviceTokenResponse>(await _api.PostAsync(
            "/api/devices/token",
            new DeviceTokenRequest { DeviceId = registration.DeviceId, DeviceSecret = registration.DeviceSecret }));

        await using var webHub = await HubTestClient.ConnectAsync(factory, web.AccessToken);
        await using var deviceHub = await HubTestClient.ConnectAsync(factory, deviceToken.AccessToken);

        await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken);

        await webHub.StatusEvents.WaitForAsync(e => e.DeviceId == device.Id && e.Status == DeviceStatus.Paused);
        await deviceHub.StatusEvents.WaitForAsync(e => e.DeviceId == device.Id && e.Status == DeviceStatus.Paused);
    }

    // --- Desconectar todo ---

    [Fact]
    public async Task DisconnectAll_RevokesTheLinks_AndRepeatingItIsHarmless()
    {
        var (web, _, _) = await CreateAccountWithLinkedPhoneAsync();

        var first = await TestApi.ReadAsync<DisconnectAllResponse>(
            await _api.PostAsync("/api/pairing/disconnect-all", accessToken: web.AccessToken));
        var second = await TestApi.ReadAsync<DisconnectAllResponse>(
            await _api.PostAsync("/api/pairing/disconnect-all", accessToken: web.AccessToken));

        Assert.Equal(1, first.RevokedLinks);
        Assert.Equal(0, second.RevokedLinks);
        Assert.Null(Assert.Single(await ListDevicesAsync(web.AccessToken)).ActiveLink);
    }

    [Fact]
    public async Task DisconnectAll_DoesNotTouchOtherAccounts()
    {
        var (otherWeb, _, otherLink) = await CreateAccountWithLinkedPhoneAsync();
        var (web, _, _) = await CreateAccountWithLinkedPhoneAsync();

        await _api.PostAsync("/api/pairing/disconnect-all", accessToken: web.AccessToken);

        Assert.Equal(otherLink.Id, Assert.Single(await ListDevicesAsync(otherWeb.AccessToken)).ActiveLink?.Id);
    }

    // --- Actividad ---

    [Fact]
    public async Task Activity_IsNewestFirst_Paginated_AndHasNoSensitiveFields()
    {
        var (web, device, _) = await CreateAccountWithLinkedPhoneAsync();
        await _api.PostAsync($"/api/devices/{device.Id}/pause", accessToken: web.AccessToken);

        var all = await TestApi.ReadAsync<ActivityPageResponse>(
            await _api.GetAsync("/api/activity?take=50", web.AccessToken));
        Assert.True(all.Items.Count >= 6);
        Assert.Equal("device.paused", all.Items[0].Type);
        Assert.Equal("Agente en pausa", all.Items[0].Text);
        Assert.Contains(all.Items, i => i.Type == "user.registered" && i.Text == "Cuenta creada");
        Assert.True(all.Items.Zip(all.Items.Skip(1)).All(pair => pair.First.OccurredAt >= pair.Second.OccurredAt));

        // Paginación de dos en dos: mismos eventos, en el mismo orden, sin repetidos ni huecos.
        var collected = new List<ActivityItemDto>();
        var url = "/api/activity?take=2";
        while (true)
        {
            var page = await TestApi.ReadAsync<ActivityPageResponse>(await _api.GetAsync(url, web.AccessToken));
            collected.AddRange(page.Items);
            if (page.NextBefore is not { } next)
            {
                break;
            }

            url = $"/api/activity?take=2&before={Uri.EscapeDataString(next.ToString("O"))}";
        }

        Assert.Equal(all.Items.Select(i => i.Id), collected.Select(i => i.Id));

        // Solo id, tipo, texto y fecha: nunca IP ni detalles internos.
        var raw = await (await _api.GetAsync("/api/activity", web.AccessToken)).Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(raw);
        var fields = json.RootElement.GetProperty("items")[0].EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(["id", "type", "text", "occurredAt"], fields);
    }

    [Fact]
    public async Task Activity_OfAnotherAccount_IsNotVisible()
    {
        await CreateAccountWithLinkedPhoneAsync();
        var stranger = await _api.RegisterAndLoginAsync(TestApi.NewEmail(), ClientType.Web);

        var page = await TestApi.ReadAsync<ActivityPageResponse>(await _api.GetAsync("/api/activity", stranger.AccessToken));

        Assert.Equal(["auth.login", "user.registered"], page.Items.Select(i => i.Type));
    }

    private Task<HttpResponseMessage> CreateCodeAsync(string webAccessToken, Guid deviceId) =>
        factory.WhileDeviceOnlineAsync(deviceId, () =>
            _api.PostAsync("/api/pairing/sessions", new CreatePairingSessionRequest { DeviceId = deviceId }, webAccessToken));

    private async Task<List<DeviceOverviewDto>> ListDevicesAsync(string accessToken) =>
        await TestApi.ReadAsync<List<DeviceOverviewDto>>(await _api.GetAsync("/api/devices", accessToken));

    /// <summary>Cuenta con un PC vinculado y un celular enlazado por código.</summary>
    private async Task<(AuthResponse Web, DeviceDto Device, LinkDto Link)> CreateAccountWithLinkedPhoneAsync()
    {
        var email = TestApi.NewEmail();
        var web = await _api.RegisterAndLoginAsync(email, ClientType.Web);
        var (_, device) = await _api.RegisterAndClaimDeviceAsync(web.AccessToken);
        var pairing = await TestApi.ReadAsync<PairingSessionResponse>(await CreateCodeAsync(web.AccessToken, device.Id));
        var mobile = await _api.LoginAsync(email, ClientType.Mobile);
        var link = await TestApi.ReadAsync<LinkDto>(await _api.PostAsync(
            "/api/pairing/redeem", new RedeemPairingCodeRequest { Code = pairing.Code }, mobile.AccessToken));

        return (web, device, link);
    }
}
