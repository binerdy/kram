namespace Kram.Tests.Support;

internal sealed class TestClock : TimeProvider
{
    private readonly List<Alarm> alarms = [];
    private DateTimeOffset now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => this.now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var alarm = new Alarm(this, () => callback(state));
        alarm.Change(dueTime, period);
        this.alarms.Add(alarm);
        return alarm;
    }

    public void Pass(TimeSpan time)
    {
        this.now += time;
        foreach (var alarm in this.alarms.ToList())
        {
            alarm.Look();
        }
    }

    public void PassDays(int days) => this.Pass(TimeSpan.FromDays(days));

    private sealed class Alarm(TestClock clock, Action ring) : ITimer
    {
        private DateTimeOffset? due;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            this.due = dueTime == Timeout.InfiniteTimeSpan ? null : clock.now + dueTime;
            return true;
        }

        public void Look()
        {
            if (this.due <= clock.now)
            {
                this.due = null;
                ring();
            }
        }

        public void Dispose() => this.due = null;

        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
