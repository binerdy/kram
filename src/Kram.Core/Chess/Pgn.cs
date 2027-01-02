using System.Globalization;
using System.Text.RegularExpressions;

namespace Kram.Core.Chess;

// The text almost every chess program can write: facts in square brackets, then the moves with comments and variations.
public static partial class Pgn
{
    private static readonly string[] MoveSigns = [string.Empty, "!", "?", "!!", "??", "!?", "?!"];

    // A file may hold many games. Each comes back as it was written.
    public static IEnumerable<string> Split(string text)
    {
        var start = 0;
        var hasMoves = false;
        foreach (Match token in TokenPattern().Matches(text))
        {
            if (token.Groups["fact"].Success && hasMoves)
            {
                yield return text[start..token.Index].Trim();
                (start, hasMoves) = (token.Index, false);
            }

            hasMoves |= MoveText.IsMove(token.Value) || token.Groups["result"].Success;
            if (token.Groups["result"].Success)
            {
                yield return text[start..(token.Index + token.Length)].Trim();
                (start, hasMoves) = (token.Index + token.Length, false);
            }
        }

        if (hasMoves)
        {
            yield return text[start..].Trim();
        }
    }

    public static ChessGame Read(string text)
    {
        var facts = new Dictionary<string, string>();
        var tokens = TokenPattern().Matches(text);
        foreach (var fact in tokens.Select(token => token.Groups).Where(groups => groups["fact"].Success))
        {
            facts[fact["fact"].Value] = EscapePattern().Replace(fact["value"].Value, "$1");
        }

        var start = new GamePoint(facts.TryGetValue("FEN", out var fen) ? Fen.Read(fen) : Position.Start);
        ReadMoves(tokens, start);
        return new ChessGame(facts, start);
    }

    // The point must come from this text. Everything else in it stays letter by letter, also what programs hide in comments.
    public static string Annotate(string text, GamePoint point, string comment)
    {
        var hidden = point.Comments.SelectMany(place => HiddenPattern().Matches(text[place.Start..place.End]).Select(match => match.Value));
        var plain = SpacePattern().Replace(comment.Replace('{', '(').Replace('}', ')'), " ").Trim();
        var written = string.Join(' ', hidden.Append(plain).Where(part => part.Length > 0));
        var bare = point.Comments.OrderByDescending(place => place.Start).Aggregate(text, (rest, place) => rest.Remove(place.Start, place.End - place.Start));
        var start = point.Comments.Count > 0 ? point.Comments.Min(place => place.Start) : point.Place;
        if (written.Length == 0)
        {
            return bare;
        }

        var before = start > 0 && !char.IsWhiteSpace(bare[start - 1]) ? " " : string.Empty;
        var after = start < bare.Length && bare[start] != ')' && !char.IsWhiteSpace(bare[start]) ? " " : string.Empty;
        return bare.Insert(start, $"{before}{{{written}}}{after}");
    }

    private static void ReadMoves(MatchCollection tokens, GamePoint start)
    {
        var left = new Stack<(GamePoint At, bool IsCut)>();
        var (at, isCut) = (start, false);
        start.Place = tokens.FirstOrDefault(token => !token.Groups["fact"].Success)?.Index ?? 0;
        foreach (Match token in tokens)
        {
            switch (token)
            {
                case var _ when token.Groups["open"].Success:
                    left.Push((at, isCut));
                    at = at.Before ?? at;
                    break;
                case var _ when token.Groups["close"].Success && left.Count > 0:
                    (at, isCut) = left.Pop();
                    break;
                case var _ when isCut:
                    break;
                case var _ when token.Groups["comment"].Success:
                    at.Comment = $"{at.Comment} {Clean(token.Groups["comment"].Value)}".Trim();
                    at.Comments.Add((token.Index, token.Index + token.Length));
                    break;
                case var _ when token.Groups["number"].Success:
                    at.Mark(int.Parse(token.Groups["number"].Value, CultureInfo.InvariantCulture));
                    at.Place = token.Index + token.Length;
                    break;
                case var _ when token.Groups["sign"].Success:
                    at.Mark(Array.IndexOf(MoveSigns, token.Value));
                    at.Place = token.Index + token.Length;
                    break;
                case var _ when token.Groups["pass"].Success:
                    // Some comments let one side pass to show a threat. From there on, the rules no longer hold.
                    isCut = true;
                    break;
                case var _ when token.Groups["move"].Success:
                    at = Play(at, token.Value);
                    at.Place = token.Index + token.Length;
                    break;
            }
        }
    }

    private static GamePoint Play(GamePoint at, string text)
    {
        var move = MoveText.Read(at.Position, text) ?? throw new ChessException($"{at.Position.Count} {text}");
        var next = at.Next.FirstOrDefault(known => known.Move == move) ?? new GamePoint(at.Position.Play(move), at, move, MoveText.Print(at.Position, move));
        if (!at.Next.Contains(next))
        {
            at.Add(next);
        }

        return next;
    }

    // Programs hide arrows, clocks and scores in comments: "[%clk 0:05:00]".
    private static string Clean(string comment) => SpacePattern().Replace(HiddenPattern().Replace(comment, " "), " ").Trim();

    [GeneratedRegex("""
        \[\s*(?<fact>\w+)\s+"(?<value>(?:\\.|[^"\\])*)"\s*\]
        |\{(?<comment>[^}]*)\}
        |;(?<comment>[^\n]*)
        |^%[^\n]*
        |(?<result>(?:1-0|0-1|1/2-1/2|\*)(?![\w/-]))
        |\$(?<number>\d+)
        |\d+(?:\s*\.+|(?=\s))
        |(?<open>\()|(?<close>\))
        |(?<sign>[!?]{1,2})
        |(?<pass>--|Z0|null)
        |(?<move>[KQRBNOa-h0][^\s(){};$!?.]*)
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.Multiline)]
    private static partial Regex TokenPattern();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex EscapePattern();

    [GeneratedRegex(@"\[%[^\]]*\]")]
    private static partial Regex HiddenPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacePattern();
}
