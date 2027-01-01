namespace Kram.Core.Notes;

// What another device made of a note when both could not be put together. Without a note, it was deleted there.
public sealed record OtherVersion(string Id, string NoteId, string Device, Note? Note)
{
    public bool IsDeletion => this.Note is null;
}
