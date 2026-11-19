using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Sui.Api.Pairing;
using Sui.Api.Tests.TestSupport;

namespace Sui.Api.Tests.Pairing;

public class FailedAttemptTrackerTests
{
    private readonly FakeTimeProvider _time = new(PairingTestContext.StartTime);
    private readonly FailedAttemptTracker _tracker;

    public FailedAttemptTrackerTests()
    {
        var options = new PairingOptions { MaxFailedAttempts = 5, FailedAttemptWindowMinutes = 15 };
        _tracker = new FailedAttemptTracker(_time, Options.Create(options));
    }

    [Fact]
    public void BelowTheLimit_IsNotLockedOut()
    {
        RegisterFailures("user:a", count: 4);

        Assert.Null(_tracker.GetLockoutRemaining("user:a"));
    }

    [Fact]
    public void AtTheLimit_IsLockedOutUntilTheOldestFailureLeavesTheWindow()
    {
        // Un fallo por minuto: el primero en el minuto 0 y el quinto en el minuto 4.
        RegisterFailures("user:a", count: 5, minutesBetween: 1);

        // El bloqueo termina en el minuto 15 (minuto 0 + ventana de 15): faltan 11 minutos.
        Assert.Equal(TimeSpan.FromMinutes(11), _tracker.GetLockoutRemaining("user:a"));
    }

    [Fact]
    public void Lockout_EndsWhenTheWindowPasses()
    {
        RegisterFailures("user:a", count: 5);

        _time.Advance(TimeSpan.FromMinutes(15));

        Assert.Null(_tracker.GetLockoutRemaining("user:a"));
    }

    [Fact]
    public void Keys_AreCountedSeparately()
    {
        RegisterFailures("user:a", count: 5);

        Assert.NotNull(_tracker.GetLockoutRemaining("user:a"));
        Assert.Null(_tracker.GetLockoutRemaining("user:b"));
    }

    private void RegisterFailures(string key, int count, int minutesBetween = 0)
    {
        for (var i = 0; i < count; i++)
        {
            if (i > 0)
            {
                _time.Advance(TimeSpan.FromMinutes(minutesBetween));
            }

            _tracker.RegisterFailure(key);
        }
    }
}
