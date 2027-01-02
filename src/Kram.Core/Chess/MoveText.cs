using System.Text.RegularExpressions;

namespace Kram.Core.Chess;

// Moves the way people write them: "Nf3", "exd5", "O-O", "e8=Q+".
public static partial class MoveText
{
    private const string CastlingShort = "O-O";
    private const string CastlingLong = "O-O-O";

    public static bool IsMove(string text) => CastlingPattern().IsMatch(text) || MovePattern().IsMatch(text);

    // Null if no such move is possible here.
    public static Move? Read(Position position, string text)
    {
        var fitting = position.Moves.Where(Matcher(position, text)).ToList();
        return fitting is [var move] ? move : null;
    }

    public static string Print(Position position, Move move)
    {
        var after = position.Play(move);
        var sign = after switch { { IsMate: true } => "#", { IsCheck: true } => "+", _ => string.Empty };
        return PrintBare(position, move) + sign;
    }

    private static string PrintBare(Position position, Move move)
    {
        var piece = position.At(move.From)!.Value;
        if (IsCastling(piece, move))
        {
            return move.To.File > move.From.File ? CastlingShort : CastlingLong;
        }

        var takes = position.At(move.To) is not null || (piece.Kind == PieceKind.Pawn && move.From.File != move.To.File) ? "x" : string.Empty;
        if (piece.Kind == PieceKind.Pawn)
        {
            var start = takes.Length > 0 ? move.From.Name[..1] : string.Empty;
            var promotion = move.Promotion is { } kind ? $"={Piece.LetterOf(kind)}" : string.Empty;
            return $"{start}{takes}{move.To.Name}{promotion}";
        }

        return $"{piece.Letter}{Distinguish(position, move, piece)}{takes}{move.To.Name}";
    }

    private static string Distinguish(Position position, Move move, Piece piece)
    {
        var others = position.Moves.Where(other => other.To == move.To && other.From != move.From && position.At(other.From) == piece).Select(other => other.From).ToList();
        if (others.Count == 0)
        {
            return string.Empty;
        }

        if (others.TrueForAll(other => other.File != move.From.File))
        {
            return move.From.Name[..1];
        }

        return others.TrueForAll(other => other.Rank != move.From.Rank) ? move.From.Name[1..] : move.From.Name;
    }

    private static Func<Move, bool> Matcher(Position position, string text)
    {
        if (CastlingPattern().Match(text) is { Success: true } castling)
        {
            var isLong = castling.Groups["long"].Success;
            return move => IsCastling(position.At(move.From)!.Value, move) && (move.To.File < move.From.File) == isLong;
        }

        if (MovePattern().Match(text) is not { Success: true } match)
        {
            return _ => false;
        }

        string Group(string name) => match.Groups[name].Value;
        var kind = Group("piece") is [var letter] ? Piece.Read(letter) : PieceKind.Pawn;
        var promotion = Group("promotion") is [var wanted] ? Piece.Read(wanted) : null;
        var to = Square.Read(Group("to"));
        return move => move.To == to && move.Promotion == promotion && position.At(move.From)!.Value.Kind == kind
            && move.From.Name.StartsWith(Group("file"), StringComparison.Ordinal) && move.From.Name.EndsWith(Group("rank"), StringComparison.Ordinal);
    }

    private static bool IsCastling(Piece piece, Move move) => piece.Kind == PieceKind.King && Math.Abs(move.From.File - move.To.File) == 2;

    [GeneratedRegex("^[O0]-[O0](?<long>-[O0])?[+#]?$")]
    private static partial Regex CastlingPattern();

    [GeneratedRegex("^(?<piece>[KQRBN])?(?<file>[a-h])?(?<rank>[1-8])?[x:-]?(?<to>[a-h][1-8])(?:=?(?<promotion>[QRBNqrbn]))?[+#]*$")]
    private static partial Regex MovePattern();
}
