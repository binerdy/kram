namespace Kram.App.Updating;

internal static class Daily
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    // A clock that was set back must not stop the search for years.
    public static bool IsDue(DateTimeOffset? last, DateTimeOffset now) => last is null || now - last >= Interval || now < last;
}
