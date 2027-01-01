using Kram.Core.Notes;

namespace Kram.Core.Syncing.Shelves;

public sealed class NoteShelf(Notebook notebook) : IShelf
{
    public const string Name = "notes";

    public string Kind => Name;

    public IEnumerable<ShelfItem> Items => notebook.All.Select(note => new ShelfItem(note.Id, NoteMarkdown.Print(note)));

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => notebook.Deleted;

    public string? Find(string name) => notebook.Find(name) is { } note ? NoteMarkdown.Print(note) : null;

    public void Put(string name, string text) => notebook.TakeOver(NoteMarkdown.Read(name, text));

    public void Remove(string name) => notebook.TakeOverDeletion(name);

    public void NoteDeletion(string name, IEnumerable<string> marks) => notebook.NoteDeletion(name, marks);

    public void Announce() => notebook.Announce();

    public Combined Combine(string name, string? before, string mine, string theirs)
    {
        var (here, there) = (NoteMarkdown.Read(name, mine), NoteMarkdown.Read(name, theirs));
        var (notes, isConflict) = NoteMerge.Combine(before is null ? null : NoteMarkdown.Read(name, before), here, there);
        var (withMine, withTheirs) = (NoteMarkdown.Print(notes.Mine), NoteMarkdown.Print(notes.Theirs));
        if (!isConflict)
        {
            return new Combined(withMine);
        }

        return here.Changed > there.Changed ? new Combined(withMine, withTheirs) : new Combined(withTheirs, withMine, IsLeftOverMine: true);
    }
}
