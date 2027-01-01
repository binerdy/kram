namespace Kram.Core.Syncing;

internal sealed record Deletion(ItemKey Key, IReadOnlyList<string> Marks);
