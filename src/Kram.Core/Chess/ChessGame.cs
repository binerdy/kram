namespace Kram.Core.Chess;

// Start stands before the first move and leads to all the others.
public sealed record ChessGame(IReadOnlyDictionary<string, string> Facts, GamePoint Start)
{
    // Who learns an opening writes down one move of their own, but several replies.
    public bool IsForWhite
    {
        get
        {
            var others = this.Points.Where(point => point.Next.Count > 1).CountBy(point => point.Position.IsWhiteToMove).ToDictionary();
            var (white, black) = (others.GetValueOrDefault(true), others.GetValueOrDefault(false));
            return white < black || (white == black && this.Start.Position.IsWhiteToMove);
        }
    }

    // Each line to its end before the next one begins.
    public IEnumerable<GamePoint> Points
    {
        get
        {
            var open = new Stack<GamePoint>([this.Start]);
            while (open.TryPop(out var at))
            {
                yield return at;
                foreach (var next in at.Next.Reverse())
                {
                    open.Push(next);
                }
            }
        }
    }

    // Empty if the file does not know it. Many write a question mark then.
    public string Get(string fact) => this.Facts.GetValueOrDefault(fact, string.Empty) is var value && value.Trim('?', '.', ' ', '-').Length > 0 ? value : string.Empty;
}
