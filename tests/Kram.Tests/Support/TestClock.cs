namespace Kram.Tests.Support;

internal sealed class TestClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => this.now;

    public void Pass(TimeSpan time) => this.now += time;

    public void PassDays(int days) => this.Pass(TimeSpan.FromDays(days));
}
