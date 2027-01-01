namespace Kram.Core.Syncing;

// What a device has of one thing, told without the content. Mark is empty if it has nothing.
// Deleted holds the marks of what was deleted there, or null if nothing was. Agreed is what both devices had last, and Round says when that was.
internal sealed record InventoryRow(ItemKey Key, string Mark, IReadOnlyList<string>? Deleted, string NoteId, string Agreed, int Round)
{
    public bool Exists => this.Mark.Length > 0;

    public bool IsDeleted => this.Deleted is not null;

    public static InventoryRow Nothing(ItemKey key) => new(key, string.Empty, Deleted: null, string.Empty, string.Empty, Round: 0);
}
