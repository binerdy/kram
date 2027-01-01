namespace Kram.Core.Syncing.Shelves;

// One kind of thing that devices share. To them, everything is a text with a name.
public interface IShelf
{
    string Kind { get; }

    IEnumerable<ShelfItem> Items { get; }

    // Under each name the marks of the texts that were deleted.
    IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted { get; }

    string? Find(string name);

    void Put(string name, string text);

    void Remove(string name);

    // Something that was deleted on another device and is not here.
    void NoteDeletion(string name, IEnumerable<string> marks);

    void Announce();

    Combined Combine(string name, string? before, string mine, string theirs);
}
