namespace Kram.Core.Syncing;

// What both devices have from now on. Without a text, neither has it any more.
internal sealed record Agreement(ItemKey Key, string? Text);
