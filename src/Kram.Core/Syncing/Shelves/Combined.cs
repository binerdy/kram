namespace Kram.Core.Syncing.Shelves;

// LeftOver is the version that found no place, and waits for the person to decide.
public sealed record Combined(string Text, string? LeftOver = null, bool IsLeftOverMine = false);
