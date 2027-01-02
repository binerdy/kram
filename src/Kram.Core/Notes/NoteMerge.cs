using Kram.Core.Foundation.Merging;

namespace Kram.Core.Notes;

// Puts two versions of a note together by comparing both with the last one they had in common.
public static class NoteMerge
{
    // Both results hold every change that fits together. They differ only where both sides changed the same place.
    public static (TwoSides<Note> Notes, bool IsConflict) Combine(Note? before, Note mine, Note theirs)
    {
        var common = before ?? new Note();
        var fields = new FieldMerge();
        var name = fields.Combine(common.Name, mine.Name, theirs.Name);
        var kind = fields.Combine(common.Kind, mine.Kind, theirs.Kind);
        var description = fields.Combine(common.Description, mine.Description, theirs.Description);
        var source = CombineSources(fields, common.Source, mine.Source, theirs.Source);
        var links = CombineLinks(fields, common.Links, mine.Links, theirs.Links);
        var text = TextMerge.Combine(common.Text, mine.Text, theirs.Text);
        var shared = mine with
        {
            FormerNames = [.. mine.FormerNames.Union(theirs.FormerNames)],
            Created = Earlier(mine.Created, theirs.Created),
            Changed = Later(mine.Changed, theirs.Changed),
        };
        return (new TwoSides<Note>(
            Tidy(shared with { Name = name.Mine, Kind = kind.Mine, Description = description.Mine, Source = source.Mine, Links = links.Mine, Text = text.Mine }),
            Tidy(shared with { Name = name.Theirs, Kind = kind.Theirs, Description = description.Theirs, Source = source.Theirs, Links = links.Theirs, Text = text.Theirs })),
            fields.IsConflict || text.IsConflict);
    }

    public static Note KeepBoth(Note note, Note other) => Tidy(other.Links.Aggregate(note.CompleteFrom(other), AddMissing) with
    {
        Text = TextComparison.KeepBoth(note.Text, other.Text),
        FormerNames = [.. note.FormerNames.Union(other.FormerNames).Append(other.Name)],
    });

    private static Note AddMissing(Note note, Link link) =>
        note.Links.Any(known => IdentityOf(known) == IdentityOf(link)) ? note : note.LinkTo(link);

    // A name is never its own former name.
    private static Note Tidy(Note note) => note with { FormerNames = [.. note.FormerNames.Where(former => former.Length > 0 && former != note.Name)] };

    private static TwoSides<SourceDetails> CombineSources(FieldMerge fields, SourceDetails before, SourceDetails mine, SourceDetails theirs)
    {
        var medium = fields.Combine(before.Medium, mine.Medium, theirs.Medium);
        var author = fields.Combine(before.Author, mine.Author, theirs.Author);
        var year = fields.Combine(before.Year, mine.Year, theirs.Year);
        return new(new SourceDetails(medium.Mine, author.Mine, year.Mine), new SourceDetails(medium.Theirs, author.Theirs, year.Theirs));
    }

    private static TwoSides<IReadOnlyList<Link>> CombineLinks(FieldMerge fields, IReadOnlyList<Link> before, IReadOnlyList<Link> mine, IReadOnlyList<Link> theirs)
    {
        var combined = mine.Concat(theirs).Concat(before).DistinctBy(IdentityOf)
            .Select(link => fields.Combine(Find(before, link), Find(mine, link), Find(theirs, link)))
            .ToList();
        return new([.. combined.Select(link => link.Mine).OfType<Link>()], [.. combined.Select(link => link.Theirs).OfType<Link>()]);
    }

    private static Link? Find(IReadOnlyList<Link> links, Link wanted) => links.FirstOrDefault(link => IdentityOf(link) == IdentityOf(wanted));

    private static (LinkKind Kind, string To) IdentityOf(Link link) => (link.Kind, link.To);

    private static DateTimeOffset Earlier(DateTimeOffset one, DateTimeOffset other) => one < other ? one : other;

    private static DateTimeOffset Later(DateTimeOffset one, DateTimeOffset other) => one > other ? one : other;
}
