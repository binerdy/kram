using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

public sealed record Note
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public NoteKind Kind { get; init; }

    // One sentence that says what the note is about.
    public string Description { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    // What the person wrote, without the addresses of links and without what only extras can read. For models that only need the words.
    public string Words => LinkMarkdown.WithoutIds(ExtraText.Without(this.Text));

    public IReadOnlyList<string> Tags => HashTag.ReadAll(this.Text);

    public IReadOnlyList<Link> Links { get; init; } = [];

    public IReadOnlyList<string> FormerNames { get; init; } = [];

    public SourceDetails Source { get; init; } = new();

    public DateTimeOffset Created { get; init; }

    public DateTimeOffset Changed { get; init; }

    public Note Rename(string name)
    {
        IEnumerable<string> former = this.Name.Length > 0 && this.Name != name ? [.. this.FormerNames, this.Name] : this.FormerNames;
        return this with { Name = name, FormerNames = [.. former.Where(old => old != name).Distinct()] };
    }

    // What this note does not say about itself, it takes from the other one.
    public Note CompleteFrom(Note other) => this with
    {
        Kind = this.Kind == NoteKind.Thought ? other.Kind : this.Kind,
        Description = this.Description.Length > 0 ? this.Description : other.Description,
        Source = this.Source.IsEmpty ? other.Source : this.Source,
    };

    public Note LinkTo(Link link) => link.To == this.Id
        ? this
        : this with { Links = [.. this.Links.Where(known => known.To != link.To || known.Kind != link.Kind), link] };

    public Note Unlink(Link link) => this with { Links = [.. this.Links.Where(known => known != link)] };
}
