namespace Kram.Core.Foundation.Merging;

// Both texts hold all changes that fit together. They differ only where both sides changed the same place.
public sealed record MergedText(string Mine, string Theirs, bool IsConflict);
