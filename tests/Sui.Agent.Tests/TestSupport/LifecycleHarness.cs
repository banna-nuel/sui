using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Sui.Agent.Api;
using Sui.Agent.Configuration;
using Sui.Agent.Lifecycle;
using Sui.Agent.State;

namespace Sui.Agent.Tests.TestSupport;

/// <summary>Arma la máquina de estados con piezas falsas y la ejecuta en segundo plano.</summary>
internal sealed class LifecycleHarness : IAsyncDisposable
{
    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<AgentPhase> _history = new();
    private Task? _run;

    public LifecycleHarness(int maxBrowserOpensPerHour = 3)
    {
        Api = new FakeAgentApi(Time);
        Delay = new SteppedDelay(Time);
        Store = new AgentStateStore(_folder.Paths, new TestSecretProtector(), NullLogger<AgentStateStore>.Instance);
        Lifecycle = new AgentLifecycle(
            Api,
            new DeviceTokenSource(Api, Time),
            Store,
            Channels,
            Opener,
            Delay,
            new JitterSource(() => 0.5),
            Time,
            Options.Create(new AgentOptions
            {
                ApiBaseUrl = "https://api.sui.test",
                MaxBrowserOpensPerHour = maxBrowserOpensPerHour,
            }),
            Logger);
        Lifecycle.PhaseChanged += _history.Enqueue;
    }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    public FakeAgentApi Api { get; }

    public SteppedDelay Delay { get; }

    public AgentStateStore Store { get; }

    public FakePresenceChannelFactory Channels { get; } = new();

    public RecordingClaimUrlOpener Opener { get; } = new();

    public ListLogger<AgentLifecycle> Logger { get; } = new();

    public AgentLifecycle Lifecycle { get; }

    public IReadOnlyList<AgentPhase> History => [.. _history];

    public void Start() => _run = Task.Run(() => Lifecycle.RunAsync(_stop.Token));

    public Task WaitForPhaseAsync(AgentPhase phase) =>
        WaitForAsync(() => Lifecycle.Phase == phase, $"fase {phase}");

    public Task WaitForAsync(Func<bool> condition, string what) => Eventually.TrueAsync(condition, what);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        if (_run is not null)
        {
            await _run;
        }

        _folder.Dispose();
    }
}

internal static class Eventually
{
    public static Task TrueAsync(Func<bool> condition, string what) =>
        TrueAsync(() => Task.FromResult(condition()), what);

    public static async Task TrueAsync(Func<Task<bool>> condition, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"No se cumplió a tiempo: {what}.");
            }

            await Task.Delay(20);
        }
    }
}

/// <summary>Carpeta temporal propia de cada prueba, con su estado y sus logs.</summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "sui-agent-tests", Guid.NewGuid().ToString("N"));
        Paths = new AgentPaths(root, Path.Combine(root, "logs"));
    }

    public AgentPaths Paths { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Paths.DataDirectory, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Algún archivo de log aún abierto: la carpeta temporal se limpia sola.
        }
    }
}
