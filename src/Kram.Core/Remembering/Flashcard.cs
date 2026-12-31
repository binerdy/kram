namespace Kram.Core.Remembering;

// Checked is when the person last confirmed that the card is right. If the note changed later, the card may be outdated.
public sealed record Flashcard(string Id, string NoteId, string Question, string Solution, DateTimeOffset Checked);
