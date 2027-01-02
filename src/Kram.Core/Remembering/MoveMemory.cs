using Kram.Core.Chess;

namespace Kram.Core.Remembering;

// How well the person knows the move in each position. It shares its answers with the flashcard of the same position.
public sealed class MoveMemory
{
    private const int LastTries = 5;
    private const double NeedOfNew = 1;
    private const double MostNeed = 2;
    private const double LeastNeed = 0.05;

    private readonly AnswerLog log;
    private readonly TimeProvider time;
    private ILookup<string, GivenAnswer>? answers;

    public MoveMemory(AnswerLog log, TimeProvider time)
    {
        this.log = log;
        this.time = time;
        log.Changed += (_, _) => this.answers = null;
    }

    private DateOnly Today => Schedule.DayOf(this.time.GetUtcNow(), this.time.LocalTimeZone);

    // Only the first try counts. Whoever plays the same opening ten times a day proves it once.
    public void Add(Position position, bool isFound)
    {
        var id = ChessCard.IdOf(position);
        var last = this.AnswersTo(id).LastOrDefault();
        var isProven = last is { Answer: not Answer.NotKnown } && Schedule.DayOf(last.Time, this.time.LocalTimeZone) == this.Today;
        if (!isFound || !isProven)
        {
            this.log.Add(new GivenAnswer(id, isFound ? Answer.Good : Answer.NotKnown, this.time.GetUtcNow()));
        }
    }

    public bool IsKnown(Position position) => Schedule.For(this.AnswersTo(ChessCard.IdOf(position)), this.time.LocalTimeZone)?.Interval > 0;

    // The higher, the more often the position should come up.
    public double NeedFor(Position position)
    {
        var tries = this.AnswersTo(ChessCard.IdOf(position)).ToList();
        var need = Schedule.For(tries, this.time.LocalTimeZone) switch
        {
            null => NeedOfNew,
            { Interval: 0 } => MostNeed,
            { } progress => Math.Clamp(progress.Overdue(this.Today), LeastNeed, MostNeed),
        };
        return need * (1 + tries.TakeLast(LastTries).Count(given => given.Answer == Answer.NotKnown));
    }

    private IEnumerable<GivenAnswer> AnswersTo(string id) => (this.answers ??= this.log.ByCard)[id];
}
