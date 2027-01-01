using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;
using Kram.Core.Syncing.Shelves;

namespace Kram.Core.Syncing;

// Everything devices share, in one place. Belongs to whoever owns the notes, so only IOwner may call it.
public sealed class SharedNotes(IReadOnlyList<IShelf> shelves)
{
    // The person may be writing right now, and that counts as well.
    public event EventHandler? Looking;

    public event EventHandler? Received;

    // A version without a text says that the note was deleted on that device.
    internal static Change AskAbout(ItemKey note, string device, string? text)
    {
        var version = OtherVersions.Create(note.Name, device, text is null ? null : NoteMarkdown.Read(note.Name, text));
        return new Change(new ItemKey(VersionShelf.Name, version.Id), string.Empty, OtherVersions.Print(version));
    }

    internal Stock TakeStock()
    {
        this.Looking?.Invoke(this, EventArgs.Empty);
        var items = shelves.SelectMany(shelf => shelf.Items.Select(item => (Key: new ItemKey(shelf.Kind, item.Name), Item: item)));
        var deleted = shelves.SelectMany(shelf => shelf.Deleted.Select(gone => (Key: new ItemKey(shelf.Kind, gone.Key), Marks: gone.Value)));
        return new Stock(items.ToDictionary(item => item.Key, item => item.Item), deleted.ToDictionary(gone => gone.Key, gone => gone.Marks));
    }

    // Returns what was left alone because it changed in the meantime. The next round takes care of it.
    internal IReadOnlySet<ItemKey> Apply(IReadOnlyList<Change> changes)
    {
        this.Looking?.Invoke(this, EventArgs.Empty);
        var refused = changes.Where(change => Mark.Of(this.ShelfOf(change.Key).Find(change.Key.Name)) != change.Expected).Select(change => change.Key).ToHashSet();
        var accepted = changes.Where(change => !refused.Contains(change.Key)).SelectMany(change => new[] { change, change.Companion }).OfType<Change>().ToList();
        foreach (var change in accepted)
        {
            this.Apply(change);
        }

        foreach (var shelf in accepted.Select(change => this.ShelfOf(change.Key)).Distinct())
        {
            shelf.Announce();
        }

        if (accepted.Count > 0)
        {
            this.Received?.Invoke(this, EventArgs.Empty);
        }

        return refused;
    }

    internal Combined Combine(ItemKey key, string? before, string mine, string theirs) => this.ShelfOf(key).Combine(key.Name, before, mine, theirs);

    // Passes on what was deleted, so that it does not come back from a third device. Returns how many were new.
    internal int Learn(IReadOnlyList<Deletion> deletions)
    {
        foreach (var deletion in deletions)
        {
            this.ShelfOf(deletion.Key).NoteDeletion(deletion.Key.Name, deletion.Marks);
        }

        return deletions.Count;
    }

    private void Apply(Change change)
    {
        var shelf = this.ShelfOf(change.Key);
        if (change.Text is { } text)
        {
            shelf.Put(change.Key.Name, text);
        }
        else
        {
            shelf.Remove(change.Key.Name);
        }
    }

    private IShelf ShelfOf(ItemKey key) => shelves.FirstOrDefault(shelf => shelf.Kind == key.Kind) ?? throw new InvalidDataException($"The other device sent something unknown: {key.Kind}.");
}
