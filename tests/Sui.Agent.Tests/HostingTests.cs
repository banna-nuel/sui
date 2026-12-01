using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Sui.Agent.Hosting;
using Sui.Agent.Tests.TestSupport;

namespace Sui.Agent.Tests;

public class HostingTests
{
    [Fact]
    public void SingleInstance_SecondCopyWithTheSameFolderIsRefused_OtherFoldersAreNot()
    {
        using var folder = new TempFolder();
        using var other = new TempFolder();
        using var first = SingleInstanceGuard.Acquire(folder.Paths.DataDirectory);

        Assert.True(first.IsFirstInstance);
        Assert.False(OnAnotherThread(() => TryAcquire(folder.Paths.DataDirectory)));
        Assert.True(OnAnotherThread(() => TryAcquire(other.Paths.DataDirectory)));
    }

    [Fact]
    public void SingleInstance_AfterTheFirstCopyExits_ANewOneCanStart()
    {
        using var folder = new TempFolder();

        Assert.True(OnAnotherThread(() => TryAcquire(folder.Paths.DataDirectory)));
        Assert.True(OnAnotherThread(() => TryAcquire(folder.Paths.DataDirectory)));
    }

    [Fact]
    public void FileLog_WritesOneFilePerDay_AndKeepsSevenDays()
    {
        using var folder = new TempFolder();
        var logs = folder.Paths.LogDirectory;
        Directory.CreateDirectory(logs);
        for (var day = 1; day <= 9; day++)
        {
            File.WriteAllText(Path.Combine(logs, $"agent-202612{day:00}.log"), "viejo");
        }

        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        using var provider = new FileLoggerProvider(logs, time);
        var logger = provider.CreateLogger("Sui.Agent.Lifecycle.AgentLifecycle");

        logger.LogInformation("Estado del agente: {Phase}", "Online");

        var today = ReadShared(Path.Combine(logs, "agent-20261210.log"));
        Assert.Contains("[INF] AgentLifecycle: Estado del agente: Online", today);
        Assert.False(File.Exists(Path.Combine(logs, "agent-20261203.log")));
        Assert.True(File.Exists(Path.Combine(logs, "agent-20261204.log")));

        time.Advance(TimeSpan.FromDays(1));
        logger.LogWarning("Otro día");

        Assert.Contains("[WRN] AgentLifecycle: Otro día", ReadShared(Path.Combine(logs, "agent-20261211.log")));
        Assert.False(File.Exists(Path.Combine(logs, "agent-20261204.log")));
        Assert.True(File.Exists(Path.Combine(logs, "agent-20261205.log")));
    }

    private static bool TryAcquire(string folder)
    {
        using var guard = SingleInstanceGuard.Acquire(folder);
        return guard.IsFirstInstance;
    }

    /// <summary>Un Mutex es reentrante en el mismo hilo: la "otra copia" se simula en otro hilo.</summary>
    private static bool OnAnotherThread(Func<bool> action)
    {
        var result = false;
        var thread = new Thread(() => result = action());
        thread.Start();
        thread.Join();
        return result;
    }

    private static string ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
