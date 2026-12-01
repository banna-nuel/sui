using Microsoft.Extensions.Options;
using Sui.Agent.Api;
using Sui.Agent.Configuration;
using Sui.Agent.Realtime;
using Sui.Agent.State;
using Sui.Shared.Devices;

namespace Sui.Agent.Lifecycle;

public enum AgentPhase
{
    Starting,
    Unregistered,
    WaitingClaim,
    Claimed,
    Online,
    Reconnecting,
    Removed,
    Stopped,
}

/// <summary>
/// Máquina de estados del agente. Cada fase hace su trabajo y devuelve la siguiente:
/// <code>
/// Starting --sin estado--> Unregistered --registro--> WaitingClaim --vinculado--> Claimed
/// Claimed --el hub acepta--> Online --conexión perdida--> Reconnecting --espera--> Claimed
/// 401 del PC o DeviceRemoved --> Removed --borra el estado--> Unregistered
/// </code>
/// Los errores de red no cambian de fase: se reintenta con espera creciente y jitter.
/// </summary>
public sealed class AgentLifecycle(
    IAgentApi api,
    DeviceTokenSource tokens,
    AgentStateStore store,
    IPresenceChannelFactory channels,
    IClaimUrlOpener opener,
    IAgentDelay delay,
    JitterSource jitter,
    TimeProvider time,
    IOptions<AgentOptions> options,
    ILogger<AgentLifecycle> logger)
{
    private readonly BrowserOpenLimiter _browserOpens = new(options.Value.MaxBrowserOpensPerHour);
    private StoredCredentials? _credentials;
    private PendingClaim? _claim;
    private int _failures;

    public AgentPhase Phase { get; private set; } = AgentPhase.Starting;

    public event Action<AgentPhase>? PhaseChanged;

    private DateTimeOffset Now => time.GetUtcNow();

    public async Task RunAsync(CancellationToken stoppingToken)
    {
        var next = AgentPhase.Starting;
        try
        {
            while (true)
            {
                stoppingToken.ThrowIfCancellationRequested();
                SetPhase(next);
                try
                {
                    next = await RunPhaseAsync(next, stoppingToken);
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                {
                    // Un fallo inesperado no debe dejar el PC desconectado para siempre: se empieza de nuevo.
                    var wait = Backoff.Reconnect(_failures++, jitter.Next());
                    logger.LogError(error, "Error inesperado en la fase {Phase}; se reintentará en {Seconds:0} s.", Phase, wait.TotalSeconds);
                    await delay.WaitAsync(wait, stoppingToken);
                    next = AgentPhase.Starting;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Cierre normal del agente.
        }
        finally
        {
            SetPhase(AgentPhase.Stopped);
        }
    }

    private Task<AgentPhase> RunPhaseAsync(AgentPhase phase, CancellationToken cancellationToken) => phase switch
    {
        AgentPhase.Starting => StartAsync(cancellationToken),
        AgentPhase.Unregistered => RegisterAsync(cancellationToken),
        AgentPhase.WaitingClaim => WaitForClaimAsync(cancellationToken),
        AgentPhase.Claimed => ConnectAsync(cancellationToken),
        AgentPhase.Reconnecting => WaitToReconnectAsync(cancellationToken),
        AgentPhase.Removed => Task.FromResult(Forget()),
        _ => throw new InvalidOperationException($"La fase {phase} no tiene transición."),
    };

    /// <summary>Con estado guardado, la API dice si el PC ya está vinculado.</summary>
    private async Task<AgentPhase> StartAsync(CancellationToken cancellationToken)
    {
        _credentials = store.Load();
        if (_credentials is null)
        {
            return AgentPhase.Unregistered;
        }

        try
        {
            var self = await api.GetSelfAsync(await TokenAsync(cancellationToken), cancellationToken);
            _failures = 0;
            if (!self.IsClaimed)
            {
                return AgentPhase.WaitingClaim;
            }

            LogStatus(self.Status);
            return AgentPhase.Claimed;
        }
        catch (AgentApiException error) when (error.IsUnauthorized)
        {
            return AgentPhase.Removed;
        }
        catch (AgentApiException error)
        {
            return await RetryLaterAsync(AgentPhase.Starting, error, cancellationToken);
        }
    }

    private async Task<AgentPhase> RegisterAsync(CancellationToken cancellationToken)
    {
        RegisterDeviceResponse registration;
        try
        {
            registration = await api.RegisterAsync(options.Value.ResolveDeviceName(), cancellationToken);
        }
        catch (AgentApiException error)
        {
            return await RetryLaterAsync(AgentPhase.Unregistered, error, cancellationToken);
        }

        _credentials = new StoredCredentials(registration.DeviceId, registration.DeviceSecret);
        store.Save(_credentials);
        tokens.Forget();
        _failures = 0;
        _claim = new PendingClaim(registration.ClaimUrl, registration.ClaimExpiresAt);
        logger.LogInformation("PC registrado en Sui. Falta vincularlo a tu cuenta desde el navegador.");
        return AgentPhase.WaitingClaim;
    }

    /// <summary>
    /// Abre la página de vinculación una vez por token y consulta con espera creciente si ya se vinculó.
    /// Si el token vence, pide otro (y abre la página de nuevo, con un límite por hora).
    /// </summary>
    private async Task<AgentPhase> WaitForClaimAsync(CancellationToken cancellationToken)
    {
        var poll = 0;
        while (true)
        {
            if (_claim is null || _claim.ExpiresAt <= Now.UtcDateTime)
            {
                if (_browserOpens.NextAllowedAt(Now) is { } allowedAt)
                {
                    logger.LogInformation(
                        "Se alcanzó el límite de aperturas del navegador; se volverá a abrir a las {Time:HH:mm}.",
                        allowedAt.ToLocalTime());
                    await delay.WaitAsync(allowedAt - Now, cancellationToken);
                    continue;
                }

                try
                {
                    var renewed = await api.RenewClaimTokenAsync(await TokenAsync(cancellationToken), cancellationToken);
                    _claim = new PendingClaim(renewed.ClaimUrl, renewed.ExpiresAt);
                    _failures = 0;
                    poll = 0;
                }
                catch (AgentApiException error) when (error.IsUnauthorized)
                {
                    return AgentPhase.Removed;
                }
                catch (AgentApiException error) when (error.IsConflict)
                {
                    return Claimed();
                }
                catch (AgentApiException error)
                {
                    await RetryLaterAsync(AgentPhase.WaitingClaim, error, cancellationToken);
                    continue;
                }
            }

            if (!_claim.Opened)
            {
                OpenClaimPage(_claim);
            }

            await delay.WaitAsync(Backoff.ClaimPoll(poll++, jitter.Next()), cancellationToken);

            try
            {
                var self = await api.GetSelfAsync(await TokenAsync(cancellationToken), cancellationToken);
                _failures = 0;
                if (self.IsClaimed)
                {
                    LogStatus(self.Status);
                    return Claimed();
                }

                if (self.ClaimToken == ClaimTokenState.Expired)
                {
                    _claim = null;
                }
            }
            catch (AgentApiException error) when (error.IsUnauthorized)
            {
                return AgentPhase.Removed;
            }
            catch (AgentApiException error)
            {
                // La espera entre consultas ya crece sola; se sigue intentando.
                logger.LogWarning("No se pudo consultar si el PC ya está vinculado: {Reason}", error.Message);
            }
        }
    }

    private AgentPhase Claimed()
    {
        opener.Clear();
        _claim = null;
        // Fase 7: aquí irá la notificación de Windows. Hoy queda en el log.
        logger.LogInformation("Este PC quedó vinculado a tu cuenta.");
        return AgentPhase.Claimed;
    }

    private void OpenClaimPage(PendingClaim claim)
    {
        claim.Opened = true;
        _browserOpens.Record(Now);
        try
        {
            opener.Open(claim.Url);
            logger.LogInformation(
                "Se abrió la página para vincular este PC a tu cuenta. El enlace vence a las {ExpiresAt:HH:mm}.",
                claim.ExpiresAt.ToLocalTime());
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // Solo el tipo: el mensaje podría incluir la dirección, que lleva el token de vinculación.
            logger.LogWarning("No se pudo abrir la página de vinculación ({Reason}).", error.GetType().Name);
        }
    }

    /// <summary>Conecta al hub y se queda en línea hasta perder la conexión o ser desvinculado.</summary>
    private async Task<AgentPhase> ConnectAsync(CancellationToken cancellationToken)
    {
        await using var channel = channels.Create();
        var ended = new TaskCompletionSource<AgentPhase>(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.StatusChanged += LogStatusChange;
        channel.Removed += () => ended.TrySetResult(AgentPhase.Removed);
        channel.Closed += () => ended.TrySetResult(AgentPhase.Reconnecting);

        bool accepted;
        try
        {
            var accessToken = await TokenAsync(cancellationToken);
            accepted = await channel.ConnectAsync(() => Task.FromResult(accessToken), cancellationToken);
        }
        catch (AgentApiException error) when (error.IsUnauthorized)
        {
            return AgentPhase.Removed;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("No se pudo conectar con el servidor de Sui ({Reason}).", error.GetType().Name);
            return AgentPhase.Reconnecting;
        }

        if (!accepted)
        {
            return await ExplainRejectionAsync(cancellationToken);
        }

        _failures = 0;
        SetPhase(AgentPhase.Online);
        using (cancellationToken.Register(() => ended.TrySetCanceled(cancellationToken)))
        {
            var next = await ended.Task;
            if (next == AgentPhase.Reconnecting)
            {
                logger.LogWarning("Se perdió la conexión con el servidor de Sui.");
            }
            else
            {
                logger.LogInformation("El PC se desvinculó desde la web.");
            }

            return next;
        }
    }

    /// <summary>El hub rechazó la conexión: la API dice si el PC sigue vinculado.</summary>
    private async Task<AgentPhase> ExplainRejectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var self = await api.GetSelfAsync(await TokenAsync(cancellationToken), cancellationToken);
            return self.IsClaimed ? AgentPhase.Reconnecting : AgentPhase.WaitingClaim;
        }
        catch (AgentApiException error) when (error.IsUnauthorized)
        {
            return AgentPhase.Removed;
        }
        catch (AgentApiException)
        {
            return AgentPhase.Reconnecting;
        }
    }

    private async Task<AgentPhase> WaitToReconnectAsync(CancellationToken cancellationToken)
    {
        var wait = Backoff.Reconnect(_failures++, jitter.Next());
        logger.LogInformation("Reintentando la conexión en {Seconds:0} s.", wait.TotalSeconds);
        await delay.WaitAsync(wait, cancellationToken);
        return AgentPhase.Claimed;
    }

    /// <summary>Desvinculado o credenciales inválidas: se borra todo y se empieza de cero.</summary>
    private AgentPhase Forget()
    {
        logger.LogWarning(
            "Este PC ya no está vinculado a ninguna cuenta (se desvinculó desde la web o sus credenciales dejaron de servir). Se borra su estado y se registrará de nuevo.");
        store.Delete();
        opener.Clear();
        tokens.Forget();
        _credentials = null;
        _claim = null;
        _failures = 0;
        return AgentPhase.Unregistered;
    }

    private async Task<AgentPhase> RetryLaterAsync(AgentPhase phase, AgentApiException error, CancellationToken cancellationToken)
    {
        var wait = Backoff.Reconnect(_failures++, jitter.Next());
        logger.LogWarning("{Reason} Se reintentará en {Seconds:0} s.", error.Message, wait.TotalSeconds);
        await delay.WaitAsync(wait, cancellationToken);
        return phase;
    }

    private Task<string> TokenAsync(CancellationToken cancellationToken) =>
        tokens.GetAsync(_credentials ?? throw new InvalidOperationException("El agente no tiene credenciales."), cancellationToken);

    private void LogStatusChange(DeviceStatus status) => LogStatus(status, changed: true);

    private void LogStatus(DeviceStatus status, bool changed = false)
    {
        if (status == DeviceStatus.Paused)
        {
            logger.LogInformation("Agente en pausa desde la web: no aceptará órdenes hasta que se reanude.");
        }
        else if (status == DeviceStatus.Active && changed)
        {
            logger.LogInformation("Agente reanudado desde la web.");
        }
    }

    private void SetPhase(AgentPhase phase)
    {
        if (Phase == phase)
        {
            return;
        }

        Phase = phase;
        logger.LogInformation("Estado del agente: {Phase} ({Description}).", phase, Describe(phase));
        PhaseChanged?.Invoke(phase);
    }

    private static string Describe(AgentPhase phase) => phase switch
    {
        AgentPhase.Starting => "iniciando",
        AgentPhase.Unregistered => "sin registrar",
        AgentPhase.WaitingClaim => "esperando que lo vincules desde el navegador",
        AgentPhase.Claimed => "vinculado, conectando",
        AgentPhase.Online => "en línea",
        AgentPhase.Reconnecting => "reconectando",
        AgentPhase.Removed => "desvinculado",
        AgentPhase.Stopped => "detenido",
        _ => phase.ToString(),
    };

    private sealed class PendingClaim(string url, DateTime expiresAt)
    {
        public string Url { get; } = url;

        public DateTime ExpiresAt { get; } = expiresAt;

        public bool Opened { get; set; }
    }
}
