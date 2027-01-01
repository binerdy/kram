namespace Kram.Core.Syncing;

// Counts only if the thing still has the mark that the change was made for. Without a text it is deleted.
// Companion is another version that waits for a decision, and comes and goes with this change.
internal sealed record Change(ItemKey Key, string Expected, string? Text, Change? Companion = null);
