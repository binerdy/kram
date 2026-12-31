namespace Kram.Core.Remembering;

// Interval is the number of days until the card comes back; zero means it is still being learned today.
public sealed record CardProgress(DateOnly Due, int Interval, DateOnly FirstSeen, DateOnly LastSeen)
{
    // A card is most likely forgotten when it waited long compared to its interval.
    public double Overdue(DateOnly today) => (today.DayNumber - this.LastSeen.DayNumber) / (double)Math.Max(1, this.Interval);
}
