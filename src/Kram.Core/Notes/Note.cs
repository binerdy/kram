namespace Kram.Core.Notes;

// A thought, or a source if it has details of one.
public sealed record Note
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public IReadOnlyList<Link> Links { get; init; } = [];

    public IReadOnlyList<string> FormerNames { get; init; } = [];

    public SourceDetails? Source { get; init; }

    public DateTimeOffset Created { get; init; }

    public DateTimeOffset Changed { get; init; }

    public Note Rename(string name)
    {
        IEnumerable<string> former = this.Name.Length > 0 && this.Name != name ? [.. this.FormerNames, this.Name] : this.FormerNames;
        return this with { Name = name, FormerNames = [.. former.Where(old => old != name).Distinct()] };
    }

    public Note LinkTo(Link link) => link.To == this.Id
        ? this
        : this with { Links = [.. this.Links.Where(known => known.To != link.To || known.Kind != link.Kind), link] };

    public Note Unlink(Link link) => this with { Links = [.. this.Links.Where(known => known != link)] };
}
