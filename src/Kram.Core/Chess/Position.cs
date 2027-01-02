using System.Globalization;

namespace Kram.Core.Chess;

// Where every piece stands and whose turn it is. It never changes: a move leads to a new position.
public sealed class Position
{
    private const int KingFile = 4;
    private const int ShortFile = 6;
    private const int LongFile = 2;

    private static readonly (int Files, int Ranks)[] Straight = [(0, 1), (1, 0), (0, -1), (-1, 0)];
    private static readonly (int Files, int Ranks)[] Diagonal = [(1, 1), (1, -1), (-1, -1), (-1, 1)];
    private static readonly (int Files, int Ranks)[] Around = [.. Straight, .. Diagonal];
    private static readonly (int Files, int Ranks)[] Jumps = [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];
    private static readonly PieceKind[] Promotions = [PieceKind.Queen, PieceKind.Rook, PieceKind.Bishop, PieceKind.Knight];

    private readonly Piece?[] board;
    private readonly Lazy<IReadOnlyList<Move>> moves;

    internal Position(Piece?[] board)
    {
        this.board = board;
        this.moves = new(() => [.. this.FindMoves().Where(move => !this.Play(move).IsAttacked(this.KingOf(this.IsWhiteToMove, move), !this.IsWhiteToMove))]);
    }

    public static Position Start { get; } = Fen.Read("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");

    public bool IsWhiteToMove { get; init; } = true;

    public Castling Castling { get; init; }

    // The square a pawn has just jumped over.
    public Square? Passed { get; init; }

    public int QuietMoves { get; init; }

    public int Number { get; init; } = 1;

    // "12." before a move of White, "12..." before one of Black.
    public string Count => string.Concat(this.Number.ToString(CultureInfo.InvariantCulture), this.IsWhiteToMove ? "." : "...");

    public IReadOnlyList<Move> Moves => this.moves.Value;

    public bool IsCheck => this.KingOf(this.IsWhiteToMove) is { } king && this.IsAttacked(king, !this.IsWhiteToMove);

    public bool IsMate => this.IsCheck && this.Moves.Count == 0;

    public Piece? At(Square square) => this.board[square.Index];

    public Position Play(Move move)
    {
        var after = (Piece?[])this.board.Clone();
        var piece = this.At(move.From)!.Value;
        after[move.From.Index] = null;
        after[move.To.Index] = move.Promotion is { } kind ? piece with { Kind = kind } : piece;
        var isPawn = piece.Kind == PieceKind.Pawn;
        if (isPawn && move.To == this.Passed)
        {
            after[new Square(move.To.File, move.From.Rank).Index] = null;
        }

        if (piece.Kind == PieceKind.King && Math.Abs(move.To.File - move.From.File) == 2)
        {
            var (from, to) = move.To.File == ShortFile ? (Square.PerSide - 1, ShortFile - 1) : (0, LongFile + 1);
            after[new Square(to, move.From.Rank).Index] = after[new Square(from, move.From.Rank).Index];
            after[new Square(from, move.From.Rank).Index] = null;
        }

        return new Position(after)
        {
            IsWhiteToMove = !this.IsWhiteToMove,
            Castling = this.Castling & ~LostBy(move.From) & ~LostBy(move.To),
            Passed = isPawn && Math.Abs(move.To.Rank - move.From.Rank) == 2 ? new Square(move.From.File, (move.From.Rank + move.To.Rank) / 2) : null,
            QuietMoves = isPawn || this.At(move.To) is not null ? 0 : this.QuietMoves + 1,
            Number = this.Number + (this.IsWhiteToMove ? 0 : 1),
        };
    }

    private static Castling LostBy(Square touched) => touched.Name switch
    {
        "e1" => Castling.WhiteShort | Castling.WhiteLong,
        "h1" => Castling.WhiteShort,
        "a1" => Castling.WhiteLong,
        "e8" => Castling.BlackShort | Castling.BlackLong,
        "h8" => Castling.BlackShort,
        "a8" => Castling.BlackLong,
        _ => Castling.None,
    };

    private Square? KingOf(bool isWhite, Move? move = null)
    {
        foreach (var square in Square.All)
        {
            if (this.At(square) is { Kind: PieceKind.King } king && king.IsWhite == isWhite)
            {
                return move is { } moved && moved.From == square ? moved.To : square;
            }
        }

        return null;
    }

    private bool IsAttacked(Square? target, bool byWhite)
    {
        if (target is not { } square)
        {
            return false;
        }

        var back = byWhite ? -1 : 1;
        return this.Stands(square.Step(-1, back), PieceKind.Pawn, byWhite)
            || this.Stands(square.Step(1, back), PieceKind.Pawn, byWhite)
            || Array.Exists(Jumps, jump => this.Stands(square.Step(jump.Files, jump.Ranks), PieceKind.Knight, byWhite))
            || Array.Exists(Around, step => this.Stands(square.Step(step.Files, step.Ranks), PieceKind.King, byWhite))
            || Array.Exists(Straight, way => this.IsReached(square, way, PieceKind.Rook, byWhite))
            || Array.Exists(Diagonal, way => this.IsReached(square, way, PieceKind.Bishop, byWhite));
    }

    private bool Stands(Square square, PieceKind kind, bool isWhite) => square.IsOnBoard && this.At(square) == new Piece(kind, isWhite);

    private bool IsReached(Square square, (int Files, int Ranks) way, PieceKind kind, bool byWhite)
    {
        for (var next = square.Step(way.Files, way.Ranks); next.IsOnBoard; next = next.Step(way.Files, way.Ranks))
        {
            if (this.At(next) is { } piece)
            {
                return piece.IsWhite == byWhite && (piece.Kind == kind || piece.Kind == PieceKind.Queen);
            }
        }

        return false;
    }

    // These may still leave the own king in check.
    private IEnumerable<Move> FindMoves() => Square.All.Where(square => this.At(square)?.IsWhite == this.IsWhiteToMove).SelectMany(from => this.At(from)!.Value.Kind switch
    {
        PieceKind.Pawn => this.FindPawnMoves(from),
        PieceKind.Knight => this.FindSteps(from, Jumps),
        PieceKind.Bishop => this.FindLines(from, Diagonal),
        PieceKind.Rook => this.FindLines(from, Straight),
        PieceKind.Queen => this.FindLines(from, Around),
        _ => this.FindSteps(from, Around).Concat(this.FindCastling(from)),
    });

    private IEnumerable<Move> FindSteps(Square from, (int Files, int Ranks)[] steps) =>
        steps.Select(step => from.Step(step.Files, step.Ranks)).Where(to => to.IsOnBoard && this.At(to)?.IsWhite != this.IsWhiteToMove).Select(to => new Move(from, to));

    private IEnumerable<Move> FindLines(Square from, (int Files, int Ranks)[] ways)
    {
        foreach (var (files, ranks) in ways)
        {
            for (var to = from.Step(files, ranks); to.IsOnBoard && this.At(to)?.IsWhite != this.IsWhiteToMove; to = to.Step(files, ranks))
            {
                yield return new Move(from, to);
                if (this.At(to) is not null)
                {
                    break;
                }
            }
        }
    }

    private IEnumerable<Move> FindPawnMoves(Square from)
    {
        var (ahead, home, goal) = this.IsWhiteToMove ? (1, 1, Square.PerSide - 1) : (-1, Square.PerSide - 2, 0);
        var targets = new List<Square>();
        if (from.Step(0, ahead) is { IsOnBoard: true } one && this.At(one) is null)
        {
            targets.Add(one);
            if (from.Rank == home && this.At(one.Step(0, ahead)) is null)
            {
                targets.Add(one.Step(0, ahead));
            }
        }

        targets.AddRange(new[] { from.Step(-1, ahead), from.Step(1, ahead) }.Where(to => to.IsOnBoard && (to == this.Passed || this.At(to)?.IsWhite == !this.IsWhiteToMove)));
        return targets.SelectMany(to => to.Rank == goal ? Promotions.Select(kind => new Move(from, to, kind)) : [new Move(from, to)]);
    }

    private IEnumerable<Move> FindCastling(Square king)
    {
        var (toShort, toLong, home) = this.IsWhiteToMove ? (Castling.WhiteShort, Castling.WhiteLong, 0) : (Castling.BlackShort, Castling.BlackLong, Square.PerSide - 1);
        if (king != new Square(KingFile, home) || this.IsCheck)
        {
            yield break;
        }

        if (this.Castling.HasFlag(toShort) && this.CanPass(home, [5, 6], [5, 6]))
        {
            yield return new Move(king, new Square(ShortFile, home));
        }

        if (this.Castling.HasFlag(toLong) && this.CanPass(home, [1, 2, 3], [2, 3]))
        {
            yield return new Move(king, new Square(LongFile, home));
        }
    }

    private bool CanPass(int rank, int[] empty, int[] safe) =>
        Array.TrueForAll(empty, file => this.At(new Square(file, rank)) is null) && !Array.Exists(safe, file => this.IsAttacked(new Square(file, rank), !this.IsWhiteToMove));
}
