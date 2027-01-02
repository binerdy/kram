using System.IO.Compression;
using System.Text;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.Core.Exporting;

// Writes everything as ordinary Markdown that any program can read. Afterwards nothing protects these files any more.
public static class MarkdownExport
{
    private const string Index = "index.md";
    private const string Cards = "flashcards";
    private const string Versions = "other-versions";

    public static async Task WriteFolderAsync(string folder, IReadOnlyCollection<Note> notes, IReadOnlyCollection<Flashcard> cards, IReadOnlyCollection<OtherVersion> versions, CancellationToken cancellation)
    {
        foreach (var (name, text) in Print(notes, cards, versions))
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, text, cancellation).ConfigureAwait(false);
        }
    }

    // One file, for systems where an app may not fill a folder.
    public static async Task WriteZipAsync(Stream target, IReadOnlyCollection<Note> notes, IReadOnlyCollection<Flashcard> cards, IReadOnlyCollection<OtherVersion> versions, CancellationToken cancellation)
    {
        var zip = new ZipArchive(target, ZipArchiveMode.Create, leaveOpen: true);
        await using (zip.ConfigureAwait(false))
        {
            foreach (var (name, text) in Print(notes, cards, versions))
            {
                var file = await zip.CreateEntry(name).OpenAsync(cancellation).ConfigureAwait(false);
                await using (file.ConfigureAwait(false))
                {
                    await file.WriteAsync(Encoding.UTF8.GetBytes(text), cancellation).ConfigureAwait(false);
                }
            }
        }
    }

    private static IEnumerable<(string Name, string Text)> Print(IReadOnlyCollection<Note> notes, IReadOnlyCollection<Flashcard> cards, IReadOnlyCollection<OtherVersion> versions) =>
    [
        (Index, OpenKnowledge.PrintIndex(notes)),
        .. notes.Select(note => ($"{note.Id}.md", OpenKnowledge.Print(note))),
        .. cards.Select(card => ($"{Cards}/{card.Id}.md", OpenKnowledge.Print(card))),
        .. versions.Where(version => !version.IsDeletion).Select(version => ($"{Versions}/{version.Id}.md", OpenKnowledge.Print(version))),
    ];
}
