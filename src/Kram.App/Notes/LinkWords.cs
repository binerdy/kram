using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.Core.Links;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Puts links into words.
public static class LinkWords
{
    private const string Ending = ".md";

    public static string NameOf(LinkKind kind) => Texts.Get($"link.{kind}");

    public static string NameOf(Side side) => Texts.Get($"side.{side}");

    // The id of the note a link in a text leads to, or null if it leads somewhere else.
    public static string? NoteIn(string target) => target.EndsWith(Ending, StringComparison.Ordinal) && !target.Contains(':', StringComparison.Ordinal) ? target[..^Ending.Length] : null;

    // A link that still uses a former name shows the new one next to it. A link to a deleted note is only text.
    public static IReadOnlyList<Block> Resolve(IReadOnlyList<Block> blocks, Notebook notebook) =>
        [.. blocks.Select(block => block with { Pieces = [.. block.Pieces.Select(piece => Resolve(piece, notebook))] })];

    private static Piece Resolve(Piece piece, Notebook notebook)
    {
        if (NoteIn(piece.Target) is not { } id)
        {
            return piece;
        }

        return notebook.Find(id) switch
        {
            null => piece with { Target = string.Empty },
            { } note when note.FormerNames.Contains(piece.Text, StringComparer.CurrentCultureIgnoreCase) => piece with { Text = $"{piece.Text} ({note.Name})" },
            _ => piece,
        };
    }
}
