namespace Kram.Core.Remembering;

// Decides which cards are worth the person's time today. A card that cannot be asked at the moment waits outside the plan.
public sealed class StudyPlan(CardBox cards, AnswerLog log, TimeProvider time, Predicate<Flashcard>? canAsk = null)
{
    // Of the cards for one day, at most every third is a new one. Otherwise the old ones pile up.
    private const int NewShare = 3;

    public DateOnly Today => Schedule.DayOf(time.GetUtcNow(), time.LocalTimeZone);

    public IEnumerable<Flashcard> Cards => cards.All.Where(card => canAsk?.Invoke(card) != false);

    public static int NewPerDay(int dailyLimit) => Math.Max(1, dailyLimit / NewShare);

    public IReadOnlyList<Flashcard> ForToday(int dailyLimit)
    {
        var today = this.Today;
        var all = this.Look();
        var seen = all.Where(card => card.Progress?.LastSeen == today && card.Progress.Interval > 0).ToList();
        var room = Math.Max(0, dailyLimit - seen.Count);
        var waiting = InOrder(all.Where(card => card.Progress?.Due <= today), today).Take(room).ToList();
        var newOnes = Math.Min(room - waiting.Count, Math.Max(0, NewPerDay(dailyLimit) - all.Count(card => card.Progress?.FirstSeen == today)));
        return [.. waiting, .. all.Where(card => card.Progress is null).OrderBy(card => card.Card.Checked).Take(newOnes).Select(card => card.Card)];
    }

    // Everything about some notes, wherever the cards stand, because the person asked for it.
    public IReadOnlyList<Flashcard> About(IReadOnlySet<string> noteIds)
    {
        var chosen = this.Look().Where(card => noteIds.Contains(card.Card.NoteId)).ToList();
        return [.. InOrder(chosen.Where(card => card.Progress is not null), this.Today), .. chosen.Where(card => card.Progress is null).Select(card => card.Card)];
    }

    public Flashcard Answer(Flashcard card, Answer answer)
    {
        log.Add(new GivenAnswer(card.Id, answer, time.GetUtcNow()));
        return card;
    }

    public CardProgress? ProgressOf(Flashcard card) => Schedule.For(log.ByCard[card.Id], time.LocalTimeZone);

    public WaitingCards Forecast(int dailyLimit)
    {
        var all = this.Look();
        var due = all.Where(card => card.Progress is not null).CountBy(card => card.Progress!.Due).ToDictionary();
        return new WaitingCards(this.Today, this.ForToday(dailyLimit).Count, dailyLimit, all.Count(card => card.Progress is null), due);
    }

    private static IEnumerable<Flashcard> InOrder(IEnumerable<Seen> cards, DateOnly today) =>
        cards.OrderByDescending(card => card.Progress!.Overdue(today)).Select(card => card.Card);

    private List<Seen> Look()
    {
        var answers = log.ByCard;
        return [.. this.Cards.Select(card => new Seen(card, Schedule.For(answers[card.Id], time.LocalTimeZone)))];
    }

    private sealed record Seen(Flashcard Card, CardProgress? Progress);
}
