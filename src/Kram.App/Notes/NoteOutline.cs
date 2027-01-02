using Kram.Core.Links;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// The notes as a file list shows its folders: topics first, and beneath each what is part of it.
public sealed class NoteOutline(LinkWeb web, FoldedTopics folded)
{
    public IEnumerable<NoteRow> ReadAll(IReadOnlyCollection<Note> notes)
    {
        var fields = web.Fields;

        // Links made on two devices can form a circle that no field leads to. Its notes must not vanish.
        var placed = fields.SelectMany(field => web.Beneath(field.Id).Append(field.Id)).ToHashSet();
        return fields.SelectMany(field => this.ReadFrom(field, []))
            .Concat(notes.Where(note => !placed.Contains(note.Id)).OrderByDescending(note => note.Changed).Select(note => new NoteRow(note, [], 0, isFolded: false)));
    }

    public IEnumerable<NoteRow> ReadBeneath(NoteRow topic) => web.PartsOf(topic.Id)
        .Where(part => !topic.Path.Contains(part.Id))
        .OrderByDescending(part => web.PartsOf(part.Id).Count > 0)
        .SelectMany(part => this.ReadFrom(part, topic.Path));

    private IEnumerable<NoteRow> ReadFrom(Note note, IReadOnlyList<string> above)
    {
        var row = new NoteRow(note, above, web.Beneath(note.Id).Count, folded.Has(note.Id));
        return row.IsTopic && !row.IsFolded ? this.ReadBeneath(row).Prepend(row) : [row];
    }
}
