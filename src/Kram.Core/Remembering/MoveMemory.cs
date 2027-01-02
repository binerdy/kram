using Kram.Core.Chess;

namespace Kram.Core.Remembering;

// How well the person knows the move in each position. It shares its answers with the flashcard of the same position.
public sealed class MoveMemory(AnswerLog log, TimeProvider time)
{
    private const int LastTries = 5;
    private const double NeedOfNew = 1;
    private const double MostNeed = 2;
    private const double LeastNeed = 0.05;

    private DateOnly Today => Schedule.DayOf(time.GetUtcNow(), time.LocalTimeZone);

    // Only the first try counts. Whoever plays the same opening ten times a day proves it once.
    public void Add(Position position, bool isFound)
    {
        var id = ChessCard.IdOf(position);
        var last = this.AnswersTo(id).LastOrDefault();
        var isProven = last is { Answer: not Answer.NotKnown } && Schedule.DayOf(last.Time, time.LocalTimeZone) == this.Today;
        if (!isFound || !isProven)
        {
            log.Add(new GivenAnswer(id, isFound ? Answer.Good : Answer.NotKnown, time.GetUtcNow()));
        }
    }

    public bool IsKnown(Position position) => Schedule.For(this.AnswersTo(ChessCard.IdOf(position)), time.LocalTimeZone)?.Interval > 0;

    // The higher, the more often the position should come up.
    public double NeedFor(Position position)
    {
        var tries = this.AnswersTo(ChessCard.IdOf(position)).ToList();
        var need = Schedule.For(tries, time.LocalTimeZone) switch
        {
            null => NeedOfNew,
            { Interval: 0 } => MostNeed,
            { } progress => Math.Clamp(progress.Overdue(this.Today), LeastNeed, MostNeed),
        };
        return need * (1 + tries.TakeLast(LastTries).Count(given => given.Answer == Answer.NotKnown));
    }

    private IEnumerable<GivenAnswer> AnswersTo(string id) => log.ByCard[id];
}
