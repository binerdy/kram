using System.Globalization;
using System.Text;

namespace Kram.Core.Chess;

// One line that describes a position, understood by every chess program.
public static class Fen
{
    private const string CastlingLetters = "KQkq";

    public static Position Read(string fen)
    {
        var parts = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rows = parts.Length > 0 ? parts[0].Split('/') : [];
        var board = new Piece?[Square.PerSide * Square.PerSide];
        if (rows.Length != Square.PerSide)
        {
            throw new ChessException(fen);
        }

        for (var row = 0; row < rows.Length; row++)
        {
            var file = 0;
            foreach (var sign in rows[row])
            {
                if (char.IsAsciiDigit(sign))
                {
                    file += sign - '0';
                }
                else if (Piece.Read(sign) is { } kind && file < Square.PerSide)
                {
                    board[new Square(file++, Square.PerSide - 1 - row).Index] = new Piece(kind, char.IsAsciiLetterUpper(sign));
                }
                else
                {
                    throw new ChessException(fen);
                }
            }
        }

        string Part(int index, string missing) => parts.Length > index ? parts[index] : missing;
        return new Position(board)
        {
            IsWhiteToMove = Part(1, "w") == "w",
            Castling = Part(2, "-").Aggregate(Castling.None, (all, letter) => CastlingLetters.IndexOf(letter, StringComparison.Ordinal) is var index and >= 0 ? all | (Castling)(1 << index) : all),
            Passed = Part(3, "-") is { Length: 2 } passed ? Square.Read(passed) : null,
            QuietMoves = int.TryParse(Part(4, "0"), CultureInfo.InvariantCulture, out var quiet) ? quiet : 0,
            Number = int.TryParse(Part(5, "1"), CultureInfo.InvariantCulture, out var number) ? number : 1,
        };
    }

    public static string Print(Position position)
    {
        var rows = Enumerable.Range(0, Square.PerSide).Select(row => PrintRow(position, Square.PerSide - 1 - row));
        var castling = string.Concat(CastlingLetters.Where((_, index) => position.Castling.HasFlag((Castling)(1 << index))));
        return string.Create(CultureInfo.InvariantCulture, $"{string.Join('/', rows)} {(position.IsWhiteToMove ? 'w' : 'b')} {(castling.Length > 0 ? castling : "-")} {position.Passed?.Name ?? "-"} {position.QuietMoves} {position.Number}");
    }

    // The same for every way that leads to this position.
    public static string PrintWithoutHistory(Position position)
    {
        var canPassBeTaken = position.Passed is { } passed && position.Moves.Any(move => move.To == passed && position.At(move.From)?.Kind == PieceKind.Pawn);
        var parts = Print(position).Split(' ');
        return string.Join(' ', [.. parts[..3], canPassBeTaken ? parts[3] : "-"]);
    }

    private static string PrintRow(Position position, int rank)
    {
        var row = new StringBuilder();
        var empty = 0;
        for (var file = 0; file < Square.PerSide; file++)
        {
            if (position.At(new Square(file, rank)) is not { } piece)
            {
                empty++;
                continue;
            }

            if (empty > 0)
            {
                row.Append(empty);
                empty = 0;
            }

            row.Append(piece.IsWhite ? piece.Letter : char.ToLowerInvariant(piece.Letter));
        }

        return empty > 0 ? row.Append(empty).ToString() : row.ToString();
    }
}
