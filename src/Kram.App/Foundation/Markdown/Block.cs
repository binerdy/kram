namespace Kram.App.Foundation.Markdown;

// Level is the size of a heading or how far an item is moved in. Mark is what stands before an item: a dot or a number.
public sealed record Block(BlockKind Kind, IReadOnlyList<Piece> Pieces, int Level = 0, string Mark = "");
