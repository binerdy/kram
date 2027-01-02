namespace Kram.Core.Chess;

// What some games together say about every position, whatever order of moves led there.
public sealed class Theory
{
    private readonly bool isWhite;
    private readonly Dictionary<string, List<GamePoint>> places;

    public Theory(IReadOnlyList<ChessGame> games, bool isWhite)
    {
        this.isWhite = isWhite;
        this.places = games.SelectMany(game => game.Points).GroupBy(point => Fen.PrintWithoutHistory(point.Position)).ToDictionary(same => same.Key, same => same.ToList());
        this.Starts = [.. games.Select(game => game.Start).DistinctBy(start => Fen.PrintWithoutHistory(start.Position))];
    }

    public IReadOnlyList<GamePoint> Starts { get; }

    public IEnumerable<QuizQuestion> Questions => this.places.Values.Select(same => this.Ask(same[0])).OfType<QuizQuestion>();

    // Null if it is the other side's turn, or if only mistakes are written down here.
    public QuizQuestion? Ask(GamePoint at)
    {
        if (at.Position.IsWhiteToMove != this.isWhite)
        {
            return null;
        }

        var good = this.MovesAt(at).Where(same => !same.Any(next => next.IsMistake)).Select(Choose).ToList();
        return good.Count > 0 ? new QuizQuestion(at, good[0], good[1..]) : null;
    }

    public IReadOnlyList<GamePoint> Next(GamePoint at) => [.. this.MovesAt(at).Select(Choose)];

    // A game may have gone on with a mistake, although a better move is known.
    public GamePoint? PlayedMistake(GamePoint at) => this.SameAs(at).SelectMany(same => same.Next.Take(1)).FirstOrDefault(next => next.IsMistake);

    private static GamePoint Choose(IEnumerable<GamePoint> same) => same.OrderByDescending(next => next.Comment.Length > 0).First();

    private IEnumerable<IGrouping<Move?, GamePoint>> MovesAt(GamePoint at) => this.SameAs(at).SelectMany(same => same.Next).GroupBy(next => next.Move);

    private List<GamePoint> SameAs(GamePoint at) => this.places[Fen.PrintWithoutHistory(at.Position)];
}
