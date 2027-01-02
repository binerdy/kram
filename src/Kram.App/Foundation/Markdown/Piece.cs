namespace Kram.App.Foundation.Markdown;

// Target is where a link or a tag leads, empty if the piece is neither.
public sealed record Piece(string Text, bool IsBold = false, bool IsItalic = false, bool IsCode = false, string Target = "");
