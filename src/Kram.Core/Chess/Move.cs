namespace Kram.Core.Chess;

// A king that castles moves two squares. The rook follows by itself.
public readonly record struct Move(Square From, Square To, PieceKind? Promotion = null)
{
    public bool IsSameWay(Move other) => this.From == other.From && this.To == other.To;
}
