using Sui.Agent.Lifecycle;

namespace Sui.Agent.Tests;

public class BackoffTests
{
    [Fact]
    public void ClaimPolling_Grows_ThenStaysAt15Seconds()
    {
        var seconds = Enumerable.Range(0, 8).Select(attempt => Backoff.ClaimPoll(attempt, 0.5).TotalSeconds);

        Assert.Equal([2, 3, 5, 8, 13, 15, 15, 15], seconds);
    }

    [Fact]
    public void Reconnect_Doubles_AndNeverExceedsOneMinute()
    {
        var seconds = Enumerable.Range(0, 9).Select(attempt => Backoff.Reconnect(attempt, 0.5).TotalSeconds);

        Assert.Equal([1, 2, 4, 8, 16, 32, 60, 60, 60], seconds);
        Assert.Equal(60, Backoff.Reconnect(50, 1).TotalSeconds);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void Jitter_StaysWithin20Percent(double random)
    {
        var delay = Backoff.ClaimPoll(3, random).TotalSeconds;

        Assert.InRange(delay, 8 * 0.8, 8 * 1.2);
        Assert.NotEqual(Backoff.ClaimPoll(3, 0.0), Backoff.ClaimPoll(3, 1.0));
    }

    [Fact]
    public void BrowserOpens_AreLimitedPerRollingHour()
    {
        var limiter = new BrowserOpenLimiter(2);
        var start = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        Assert.Null(limiter.NextAllowedAt(start));
        limiter.Record(start);
        limiter.Record(start.AddMinutes(10));

        Assert.Equal(start.AddHours(1), limiter.NextAllowedAt(start.AddMinutes(20)));
        Assert.Null(limiter.NextAllowedAt(start.AddHours(1)));
    }
}
