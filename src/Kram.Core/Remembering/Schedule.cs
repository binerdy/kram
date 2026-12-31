namespace Kram.Core.Remembering;

// Works out from all answers when a card comes back: later and later, but at least twice a year for life.
public static class Schedule
{
    public const int LongestInterval = 180;

    private const double StartingEase = 2.5;
    private const double LeastEase = 1.3;
    private const double HardGrowth = 1.2;
    private const double EasyBonus = 1.3;
    private const double KeptAfterForgetting = 0.3;

    // Null if the card was never answered.
    public static CardProgress? For(IEnumerable<GivenAnswer> answers, TimeZoneInfo zone)
    {
        CardProgress? progress = null;
        var ease = StartingEase;
        var relearned = 0;
        foreach (var given in answers)
        {
            var today = DayOf(given.Time, zone);
            var interval = progress?.Interval ?? 0;
            var waited = progress is null ? 0 : today.DayNumber - progress.LastSeen.DayNumber;
            int next;
            if (given.Answer == Answer.NotKnown)
            {
                relearned = Math.Max(relearned, (int)Math.Round(interval * KeptAfterForgetting));
                next = 0;
            }
            else if (interval == 0)
            {
                next = Math.Max(relearned, FirstInterval(given.Answer));
                relearned = 0;
            }
            else
            {
                // Who answers early has not proven more than the days that really passed.
                next = Math.Max(interval, (int)Math.Round(waited * Growth(given.Answer, ease)));
            }

            ease = Math.Max(LeastEase, ease + EaseChange(given.Answer));
            next = Math.Min(next, LongestInterval);
            progress = new CardProgress(today.AddDays(next), next, progress?.FirstSeen ?? today, today);
        }

        return progress;
    }

    public static DateOnly DayOf(DateTimeOffset time, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(time, zone);
        return new DateOnly(local.Year, local.Month, local.Day);
    }

    private static int FirstInterval(Answer answer) => answer switch
    {
        Answer.Hard => 1,
        Answer.Good => 2,
        _ => 5,
    };

    private static double Growth(Answer answer, double ease) => answer switch
    {
        Answer.Hard => HardGrowth,
        Answer.Good => ease,
        _ => ease * EasyBonus,
    };

    private static double EaseChange(Answer answer) => answer switch
    {
        Answer.NotKnown => -0.2,
        Answer.Hard => -0.15,
        Answer.Easy => 0.15,
        _ => 0,
    };
}
