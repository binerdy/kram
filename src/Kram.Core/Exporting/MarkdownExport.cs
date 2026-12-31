using System.Text;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.Core.Exporting;

// Writes everything as ordinary Markdown that any program can read. Afterwards nothing protects these files any more.
public static class MarkdownExport
{
    private const string Cards = "flashcards";

    public static async Task WriteAsync(string folder, IReadOnlyCollection<Note> notes, IReadOnlyCollection<Flashcard> cards, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);
        foreach (var note in notes)
        {
            await WriteAsync(folder, note.Id, NoteMarkdown.Print(note), cancellation).ConfigureAwait(false);
        }

        if (cards.Count > 0)
        {
            var cardFolder = Path.Combine(folder, Cards);
            Directory.CreateDirectory(cardFolder);
            foreach (var card in cards)
            {
                await WriteAsync(cardFolder, card.Id, CardBox.Print(card), cancellation).ConfigureAwait(false);
            }
        }
    }

    private static Task WriteAsync(string folder, string name, string text, CancellationToken cancellation) =>
        File.WriteAllTextAsync(Path.Combine(folder, $"{name}.md"), text, Encoding.UTF8, cancellation);
}
