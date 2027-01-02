using Kram.Core.Notes;

namespace Kram.Core.Links;

// All links of all notes at one moment, readable from both sides.
public sealed class LinkWeb
{
    private readonly Dictionary<string, Note> notes;
    private readonly ILookup<string, Neighbour> neighbours;
    private readonly ILookup<string, string> parts;

    public LinkWeb(IEnumerable<Note> notes)
    {
        this.notes = notes.ToDictionary(note => note.Id);
        this.neighbours = this.notes.Values.SelectMany(this.LinksOf).ToLookup(link => link.Of, link => link.Neighbour);
        this.parts = this.PairsOf(LinkKind.PartOf).ToLookup(pair => pair.To, pair => pair.From);
    }

    public IReadOnlyList<Note> Topics => this.Sorted(note => this.parts.Contains(note.Id));

    public IReadOnlyList<Note> Fields => this.Sorted(note => this.parts.Contains(note.Id) && this.Around(note.Id).All(neighbour => neighbour.Side != Side.PartOf));

    public IReadOnlyList<Note> Unlinked => this.Sorted(note => !this.neighbours.Contains(note.Id));

    public IReadOnlyList<Neighbour> Around(string id) =>
        [.. this.neighbours[id].DistinctBy(neighbour => (neighbour.Note.Id, neighbour.Side)).OrderBy(neighbour => neighbour.Note.Name, StringComparer.CurrentCultureIgnoreCase)];

    public IReadOnlyList<Note> PartsOf(string id) => [.. this.parts[id].Distinct().Select(part => this.notes[part]).OrderBy(note => note.Name, StringComparer.CurrentCultureIgnoreCase)];

    // Everything that is part of this note, and part of those parts, down to the last one.
    public IReadOnlySet<string> Beneath(string id) => Follow(id, this.parts);

    // "A is part of B" and "B is part of A" cannot both be true, and the same goes for what builds on what.
    public bool WouldCircle(string from, LinkKind kind, string to) =>
        kind is LinkKind.PartOf or LinkKind.BuildsOn
        && (from == to || Follow(from, this.PairsOf(kind).ToLookup(pair => pair.To, pair => pair.From)).Contains(to));

    private static HashSet<string> Follow(string start, ILookup<string, string> steps)
    {
        var found = new HashSet<string>();
        var open = new Queue<string>([start]);
        while (open.TryDequeue(out var current))
        {
            foreach (var next in steps[current].Where(next => next != start && found.Add(next)))
            {
                open.Enqueue(next);
            }
        }

        return found;
    }

    private static (Side Here, Side There) SidesOf(LinkKind kind) => kind switch
    {
        LinkKind.PartOf => (Side.PartOf, Side.Contains),
        LinkKind.BuildsOn => (Side.BuildsOn, Side.BasisFor),
        LinkKind.Contradicts => (Side.Contradicts, Side.Contradicts),
        LinkKind.ComesFrom => (Side.ComesFrom, Side.LearnedHere),
        _ => (Side.Related, Side.Related),
    };

    private IEnumerable<(string From, string To)> PairsOf(LinkKind kind) =>
        from note in this.notes.Values
        from link in note.Links
        where link.Kind == kind && this.notes.ContainsKey(link.To)
        select (note.Id, link.To);

    private IEnumerable<(string Of, Neighbour Neighbour)> LinksOf(Note note)
    {
        foreach (var link in note.Links)
        {
            if (this.notes.TryGetValue(link.To, out var other))
            {
                var (here, there) = SidesOf(link.Kind);
                yield return (note.Id, new Neighbour(other, here, link.Reason, link));
                yield return (other.Id, new Neighbour(note, there, link.Reason, null));
            }
        }

        var sources = SourceLine.ReadAll(note.Text).SelectMany(LinkMarkdown.MentionedIn).ToHashSet();
        foreach (var id in LinkMarkdown.MentionedIn(note.Text).Where(id => id != note.Id && note.Links.All(link => link.To != id)))
        {
            if (this.notes.TryGetValue(id, out var other))
            {
                var (here, there) = SidesOf(sources.Contains(id) ? LinkKind.ComesFrom : LinkKind.Related);
                yield return (note.Id, new Neighbour(other, here, string.Empty, null));
                yield return (other.Id, new Neighbour(note, there, string.Empty, null));
            }
        }
    }

    private List<Note> Sorted(Func<Note, bool> condition) => [.. this.notes.Values.Where(condition).OrderBy(note => note.Name, StringComparer.CurrentCultureIgnoreCase)];
}
