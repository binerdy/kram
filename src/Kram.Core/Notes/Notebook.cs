using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

public sealed class Notebook
{
    private readonly SealedFolder folder;
    private readonly TimeProvider time;
    private readonly Dictionary<string, Note> notes;

    public Notebook(SealedFolder folder, TimeProvider time)
    {
        this.folder = folder;
        this.time = time;
        this.notes = folder.ReadAll().ToDictionary(stored => stored.Name, stored => NoteMarkdown.Read(stored.Name, stored.Text));
    }

    public event EventHandler? Changed;

    public IReadOnlyCollection<Note> All => this.notes.Values;

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => this.folder.Deleted;

    public Note? Find(string id) => this.notes.GetValueOrDefault(id);

    // A new note gets its id here, from the name it has now.
    public Note Save(Note note)
    {
        var saved = this.Write(note);
        this.Announce();
        return saved;
    }

    public void SaveAll(IEnumerable<Note> many)
    {
        foreach (var note in many)
        {
            this.Write(note);
        }

        this.Announce();
    }

    public void Delete(string id)
    {
        this.Remove(id);
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    // Continues one note in another: text and links move over, and everything that led to the first now leads to the second.
    public Note Join(string from, string into)
    {
        var moved = this.notes[from];
        var target = this.notes[into];
        var joined = moved.Links.Aggregate(target.CompleteFrom(moved) with { Text = $"{target.Text}\n\n{moved.Text}".Trim('\n') }, (note, link) => note.LinkTo(link));
        this.Keep(Redirect(joined, from, into) with { Changed = this.time.GetUtcNow() });
        foreach (var note in this.notes.Values.Where(note => note.Id != from && note.Id != into && LeadsTo(note, from)).ToList())
        {
            this.Keep(Redirect(note, from, into) with { Changed = this.time.GetUtcNow() });
        }

        this.Remove(from);
        this.Changed?.Invoke(this, EventArgs.Empty);
        return this.notes[into];
    }

    // From another device, with the times it has there. Whoever takes over many at once announces them at the end.
    public void TakeOver(Note note) => this.Keep(note);

    public void TakeOverDeletion(string id) => this.Remove(id);

    public void NoteDeletion(string id, IEnumerable<string> marks) => this.folder.NoteDeletion(id, marks);

    public void Announce() => this.Changed?.Invoke(this, EventArgs.Empty);

    private static bool LeadsTo(Note note, string id) => note.Links.Any(link => link.To == id) || LinkMarkdown.MentionedIn(note.Text).Contains(id);

    private static Note Redirect(Note note, string from, string to)
    {
        var emptied = note with { Text = LinkMarkdown.Redirect(note.Text, from, to), Links = [] };
        return note.Links.Aggregate(emptied, (changed, link) => changed.LinkTo(link.To == from ? link with { To = to } : link));
    }

    private Note Write(Note note)
    {
        var now = this.time.GetUtcNow();
        var isNew = note.Id.Length == 0;
        var saved = note with
        {
            Id = isNew ? ReadableId.Create(note.Name, "note", this.notes.ContainsKey) : note.Id,
            Created = isNew ? now : note.Created,
            Changed = now,
        };
        this.Keep(saved);
        return saved;
    }

    private void Keep(Note note)
    {
        this.folder.Write(note.Id, NoteMarkdown.Print(note));
        this.notes[note.Id] = note;
    }

    private void Remove(string id)
    {
        this.folder.Delete(id);
        this.notes.Remove(id);
    }
}
