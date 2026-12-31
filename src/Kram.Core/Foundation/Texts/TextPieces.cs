namespace Kram.Core.Foundation.Texts;

// Cuts a long text between paragraphs, so that every piece fits into the memory of a model.
public static class TextPieces
{
    public static IReadOnlyList<string> Cut(string text, int longest)
    {
        var pieces = new List<string>();
        var current = string.Empty;
        foreach (var paragraph in text.ReplaceLineEndings("\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries).SelectMany(paragraph => paragraph.Chunk(longest)))
        {
            var added = new string(paragraph);
            if (current.Length > 0 && current.Length + added.Length > longest)
            {
                pieces.Add(current);
                current = string.Empty;
            }

            current = current.Length == 0 ? added : $"{current}\n\n{added}";
        }

        return current.Length > 0 ? [.. pieces, current] : pieces;
    }
}
