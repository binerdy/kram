using Kram.Core.Chess;

namespace Kram.Core.Remembering;

// Chance gives a number from 0 up to 1. Positions and replies depend on it, but those that lead to something the person does not know yet come more often.
public sealed class ChessPractice(Theory theory, MoveMemory memory, Func<double> chance)
{
    private const int MostPositions = 10;

    private readonly Dictionary<string, double> needs = [];
    private readonly HashSet<string> visited = [];

    public int All => theory.Questions.Count();

    public int Known => theory.Questions.Count(question => memory.IsKnown(question.At.Position));

    public IReadOnlyList<QuizQuestion> PickPositions() =>
        [.. theory.Questions.OrderByDescending(question => Math.Pow(chance(), 1 / memory.NeedFor(question.At.Position))).Take(MostPositions)];

    public QuizQuestion? StartLine()
    {
        this.needs.Clear();
        this.visited.Clear();
        return this.Walk(this.Pick(theory.Starts));
    }

    // Plays the other side until it is the person's turn again. Null at the end of the line.
    public QuizQuestion? GoOn(QuizQuestion asked, GamePoint played) =>
        this.Walk(played) ?? (theory.PlayedMistake(asked.At) is { } mistake ? this.Walk(mistake) : null);

    private QuizQuestion? Walk(GamePoint from)
    {
        var at = from;
        while (this.visited.Add(Fen.PrintWithoutHistory(at.Position)))
        {
            if (theory.Ask(at) is { } question)
            {
                return question;
            }

            var next = theory.Next(at);
            if (next.Count == 0)
            {
                return null;
            }

            at = this.Pick(next);
        }

        return null;
    }

    private GamePoint Pick(IReadOnlyList<GamePoint> choices)
    {
        var left = chance() * choices.Sum(this.NeedFrom);
        foreach (var choice in choices)
        {
            left -= this.NeedFrom(choice);
            if (left < 0)
            {
                return choice;
            }
        }

        return choices[^1];
    }

    // The greatest need on any of the lines that go on from here.
    private double NeedFrom(GamePoint at)
    {
        var key = Fen.PrintWithoutHistory(at.Position);
        if (this.needs.TryGetValue(key, out var known))
        {
            return known;
        }

        this.needs[key] = 0;
        var question = theory.Ask(at);
        var next = question is null ? theory.Next(at) : new[] { question.Wanted, theory.PlayedMistake(at) }.OfType<GamePoint>();
        var here = question is null ? 0 : memory.NeedFor(at.Position);
        return this.needs[key] = next.Select(this.NeedFrom).Append(here).Max();
    }
}
