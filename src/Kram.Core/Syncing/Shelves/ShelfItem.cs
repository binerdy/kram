namespace Kram.Core.Syncing.Shelves;

// NoteId says which note a flashcard belongs to. Everything else has none.
public sealed record ShelfItem(string Name, string Text, string NoteId = "");
