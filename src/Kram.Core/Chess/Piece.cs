namespace Kram.Core.Chess;

// Letters as in every chess program: N is a knight, K a king.
public readonly record struct Piece(PieceKind Kind, bool IsWhite)
{
    private const string Letters = "PNBRQK";

    public char Letter => LetterOf(this.Kind);

    public static char LetterOf(PieceKind kind) => Letters[(int)kind];

    public static PieceKind? Read(char letter) => Letters.IndexOf(char.ToUpperInvariant(letter), StringComparison.Ordinal) is var kind and >= 0 ? (PieceKind)kind : null;
}
