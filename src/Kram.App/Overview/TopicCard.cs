using Kram.App.Foundation;
using Kram.App.Notes;
using Kram.Core.Links;
using Kram.Core.Notes;

namespace Kram.App.Overview;

public sealed record TopicCard(Note Note, int Beneath, string Parts)
{
    private const int MostParts = 5;

    public string Name => new NoteItem(this.Note).Name;

    public string Size => this.Beneath > 0 ? Texts.Format("overview.beneath", this.Beneath) : new NoteItem(this.Note).Detail;

    public static TopicCard From(Note note, LinkWeb web)
    {
        var parts = web.Around(note.Id).Where(neighbour => neighbour.Side == Side.Contains).Select(neighbour => neighbour.Note.Name).ToList();
        return new TopicCard(note, web.Beneath(note.Id).Count, string.Join(" · ", parts.Take(MostParts)) + (parts.Count > MostParts ? " …" : string.Empty));
    }
}
