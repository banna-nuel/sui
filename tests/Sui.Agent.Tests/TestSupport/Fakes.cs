using System.Collections.Concurrent;
using System.Net;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Sui.Agent.Api;
using Sui.Agent.Lifecycle;
using Sui.Agent.Realtime;
using Sui.Agent.State;
using Sui.Shared.Devices;

namespace Sui.Agent.Tests.TestSupport;

/// <summary>API falsa con un solo PC. Los tokens de vinculación duran 10 minutos del reloj falso.</summary>
internal sealed class FakeAgentApi(FakeTimeProvider time) : IAgentApi
{
    private readonly Lock _lock = new();
    private Guid _deviceId;
    private DateTime _claimExpiresAt;
    private int _counter;

    public volatile bool Claimed;
    public volatile bool Revoked;

    public int Registrations { get; private set; }

    public int Renewals { get; private set; }

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>Un PC ya registrado antes (lo que encontraría el agente al reiniciarse).</summary>
    public StoredCredentials ExistingDevice(bool claimed)
    {
        lock (_lock)
        {
            _deviceId = Guid.NewGuid();
            _claimExpiresAt = Now;
            Claimed = claimed;
            return new StoredCredentials(_deviceId, "secreto-existente");
        }
    }

    public Task<RegisterDeviceResponse> RegisterAsync(string deviceName, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            Registrations++;
            _deviceId = Guid.NewGuid();
            Claimed = false;
            Revoked = false;
            var claim = NextClaim();
            return Task.FromResult(new RegisterDeviceResponse(
                _deviceId, $"secreto-{_counter}", claim.ClaimToken, claim.ClaimUrl, claim.ExpiresAt));
        }
    }

    public Task<DeviceTokenResponse> GetTokenAsync(StoredCredentials credentials, CancellationToken cancellationToken)
    {
        if (Revoked || credentials.DeviceId != _deviceId)
        {
            return Unauthorized<DeviceTokenResponse>();
        }

        return Task.FromResult(new DeviceTokenResponse("token-de-acceso", Now.AddMinutes(15)));
    }

    public Task<DeviceSelfResponse> GetSelfAsync(string accessToken, CancellationToken cancellationToken)
    {
        if (Revoked)
        {
            return Unauthorized<DeviceSelfResponse>();
        }

        var claimed = Claimed;
        var state = claimed ? ClaimTokenState.None : _claimExpiresAt > Now ? ClaimTokenState.Pending : ClaimTokenState.Expired;
        return Task.FromResult(new DeviceSelfResponse(
            _deviceId,
            "PC de prueba",
            claimed,
            claimed ? DeviceStatus.Active : DeviceStatus.Unclaimed,
            state,
            claimed ? null : _claimExpiresAt));
    }

    public Task<ClaimTokenResponse> RenewClaimTokenAsync(string accessToken, CancellationToken cancellationToken)
    {
        if (Revoked)
        {
            return Unauthorized<ClaimTokenResponse>();
        }

        if (Claimed)
        {
            return Task.FromException<ClaimTokenResponse>(
                new AgentApiException(HttpStatusCode.Conflict, "device.already_claimed", "La API respondió 409."));
        }

        lock (_lock)
        {
            Renewals++;
            return Task.FromResult(NextClaim());
        }
    }

    private ClaimTokenResponse NextClaim()
    {
        _counter++;
        _claimExpiresAt = Now.AddMinutes(10);
        return new ClaimTokenResponse($"claim-{_counter}", $"https://sui.test/vincular?d=claim-{_counter}", _claimExpiresAt);
    }

    private static Task<T> Unauthorized<T>() =>
        Task.FromException<T>(new AgentApiException(HttpStatusCode.Unauthorized, "device.invalid_credentials", "La API respondió 401."));
}

internal sealed class FakePresenceChannelFactory : IPresenceChannelFactory
{
    public volatile bool Accept = true;
    public int Created;
    public int Disposed;

    public FakePresenceChannel? Current { get; private set; }

    public IPresenceChannel Create()
    {
        Interlocked.Increment(ref Created);
        return Current = new FakePresenceChannel(this);
    }
}

internal sealed class FakePresenceChannel(FakePresenceChannelFactory factory) : IPresenceChannel
{
    public event Action<DeviceStatus>? StatusChanged;

    public event Action? Removed;

    public event Action? Closed;

    public async Task<bool> ConnectAsync(Func<Task<string>> accessToken, CancellationToken cancellationToken)
    {
        await accessToken();
        return factory.Accept;
    }

    public void SimulateClosed() => Closed?.Invoke();

    public void SimulateRemoved() => Removed?.Invoke();

    public void SimulateStatus(DeviceStatus status) => StatusChanged?.Invoke(status);

    public ValueTask DisposeAsync()
    {
        Interlocked.Increment(ref factory.Disposed);
        return ValueTask.CompletedTask;
    }
}

internal sealed class RecordingClaimUrlOpener : IClaimUrlOpener
{
    private readonly ConcurrentQueue<string> _opened = new();
    private int _cleared;

    public IReadOnlyList<string> Opened => [.. _opened];

    public int Cleared => _cleared;

    public void Open(string claimUrl) => _opened.Enqueue(claimUrl);

    public void Clear() => Interlocked.Increment(ref _cleared);
}

/// <summary>Cada espera queda pendiente hasta que la prueba la suelta; al soltarla avanza el reloj.</summary>
internal sealed class SteppedDelay(FakeTimeProvider time) : IAgentDelay
{
    private readonly Channel<(TimeSpan Delay, TaskCompletionSource Done)> _pending =
        Channel.CreateUnbounded<(TimeSpan, TaskCompletionSource)>();

    public async Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _pending.Writer.WriteAsync((delay, done), cancellationToken);
        using (cancellationToken.Register(() => done.TrySetCanceled(cancellationToken)))
        {
            await done.Task;
        }
    }

    /// <summary>
    /// Espera a que el agente pida una pausa; ejecuta beforeRelease (el agente está detenido en
    /// ese punto), avanza el reloj lo pedido y la suelta. Devuelve la duración pedida.
    /// </summary>
    public async Task<TimeSpan> ReleaseNextAsync(Action? beforeRelease = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var (delay, done) = await _pending.Reader.ReadAsync(timeout.Token);
        beforeRelease?.Invoke();
        time.Advance(delay);
        done.TrySetResult();
        return delay;
    }
}

/// <summary>Esperas reales pero cortas, para la prueba de integración.</summary>
internal sealed class QuickDelay : IAgentDelay
{
    public Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(Math.Min(50, delay.TotalMilliseconds)), cancellationToken);
}

/// <summary>"Cifrado" reversible para pruebas que no necesitan DPAPI.</summary>
internal sealed class TestSecretProtector : ISecretProtector
{
    public byte[] Protect(byte[] data) => [.. data.Reverse()];

    public byte[] Unprotect(byte[] data) => [.. data.Reverse()];
}

internal sealed class ListLogger<T> : ILogger<T>
{
    private readonly ConcurrentQueue<string> _messages = new();

    public IReadOnlyList<string> Messages => [.. _messages];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _messages.Enqueue(formatter(state, exception));
}
