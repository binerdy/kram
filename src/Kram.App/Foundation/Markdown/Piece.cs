namespace Kram.App.Foundation.Markdown;

// Target is where a link leads, empty if the piece is not a link.
public sealed record Piece(string Text, bool IsBold = false, bool IsItalic = false, bool IsCode = false, string Target = "");
