namespace Kram.Core.Chess;

// A position in a game and the move that led there. The first of the next ones was played, the others are variations.
public sealed class GamePoint(Position position, GamePoint? before = null, Move? move = null, string moveText = "")
{
    private static readonly int[] Mistakes = [2, 4, 6];

    private readonly List<GamePoint> next = [];

    public Position Position => position;

    public GamePoint? Before => before;

    public GamePoint First => before?.First ?? this;

    public Move? Move => move;

    public string MoveText => moveText;

    public string Label => before is null ? string.Empty : $"{before.Position.Count} {moveText}{this.Sign}";

    public string Comment { get; internal set; } = string.Empty;

    public string Sign { get; internal set; } = string.Empty;

    public bool IsMistake { get; private set; }

    public IReadOnlyList<GamePoint> Next => this.next;

    // Where the comments stand in the text, and where the first one would go.
    internal List<(int Start, int End)> Comments { get; } = [];

    internal int Place { get; set; }

    // Leads to the same place in another reading of the same game.
    public IReadOnlyList<int> Path() => before is null ? [] : [.. before.Path(), before.next.IndexOf(this)];

    public GamePoint Follow(IReadOnlyList<int> path)
    {
        var at = this;
        foreach (var index in path.TakeWhile(index => index < at.next.Count))
        {
            at = at.next[index];
        }

        return at;
    }

    internal void Add(GamePoint point) => this.next.Add(point);

    // The numbers every chess program uses: 1 is "!", 2 is "?", 3 is "!!", 4 is "??", 5 is "!?" and 6 is "?!".
    internal void Mark(int number)
    {
        this.IsMistake |= Mistakes.Contains(number);
        this.Sign = number switch { 1 => "!", 2 => "?", 3 => "!!", 4 => "??", 5 => "!?", 6 => "?!", _ => this.Sign };
    }
}
