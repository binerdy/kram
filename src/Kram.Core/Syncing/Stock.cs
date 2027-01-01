using Kram.Core.Foundation.Texts;
using Kram.Core.Syncing.Shelves;

namespace Kram.Core.Syncing;

// Everything this device has at one moment.
internal sealed class Stock(IReadOnlyDictionary<ItemKey, ShelfItem> items, IReadOnlyDictionary<ItemKey, IReadOnlySet<string>> deleted)
{
    private readonly Dictionary<ItemKey, string> marks = items.ToDictionary(item => item.Key, item => Mark.Of(item.Value.Text));

    public string? TextOf(ItemKey key) => items.GetValueOrDefault(key)?.Text;

    // One mark for everything: the same on both devices means there is nothing to do.
    public string MarkOfAll() => Mark.Of(string.Join('\n', this.marks.Select(item => $"{item.Key.Kind}/{item.Key.Name} {item.Value}")
        .Concat(deleted.Select(item => $"{item.Key.Kind}/{item.Key.Name} -{string.Join('-', item.Value.Order(StringComparer.Ordinal))}"))
        .Order(StringComparer.Ordinal)));

    public bool IsSettled(AgreedTexts agreed) => this.marks.Count == agreed.Keys.Count && this.marks.All(item => agreed.Find(item.Key)?.Mark == item.Value);

    public IReadOnlyList<InventoryRow> List(AgreedTexts agreed) =>
        [.. items.Keys.Union(deleted.Keys).Union(agreed.Keys).Select(key => new InventoryRow(
            key,
            this.marks.GetValueOrDefault(key, string.Empty),
            deleted.GetValueOrDefault(key)?.ToList(),
            items.GetValueOrDefault(key)?.NoteId ?? string.Empty,
            agreed.Find(key)?.Mark ?? string.Empty,
            agreed.Find(key)?.Round ?? 0))];
}
