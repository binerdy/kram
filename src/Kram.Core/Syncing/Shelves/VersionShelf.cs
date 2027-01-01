using Kram.Core.Notes;

namespace Kram.Core.Syncing.Shelves;

// A decision made on one device counts on all of them.
public sealed class VersionShelf(OtherVersions versions) : IShelf
{
    public const string Name = "versions";

    public string Kind => Name;

    public IEnumerable<ShelfItem> Items => versions.All.Select(version => new ShelfItem(version.Id, OtherVersions.Print(version)));

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => versions.Deleted;

    public string? Find(string name) => versions.All.FirstOrDefault(version => version.Id == name) is { } version ? OtherVersions.Print(version) : null;

    public void Put(string name, string text) => versions.TakeOver(OtherVersions.Read(name, text));

    public void Remove(string name) => versions.TakeOverDeletion(name);

    public void NoteDeletion(string name, IEnumerable<string> marks) => versions.NoteDeletion(name, marks);

    public void Announce() => versions.Announce();

    // The name follows from the content, so two versions with the same name are the same.
    public Combined Combine(string name, string? before, string mine, string theirs) => new(mine);
}
