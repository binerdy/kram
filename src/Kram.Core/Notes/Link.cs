namespace Kram.Core.Notes;

// To is the id of the other note and never changes. Text is what the person reads and may be anything.
public sealed record Link(LinkKind Kind, string To, string Text, string Reason = "");
