using Kram.App.Foundation;
using Kram.Core.Foundation.Merging;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// One of two versions, with everything marked that the other one does not have.
public sealed class VersionSide(string where, Note shown, Note compared, IReadOnlyList<TextPart> text)
{
    public string Where => where;

    public IReadOnlyList<TextPart> Name { get; } = [new(new NoteItem(shown).Name, shown.Name != compared.Name)];

    public IReadOnlyList<TextPart> Details { get; } = Mark([.. DetailsOf(shown)], DetailsOf(compared).ToHashSet());

    public IReadOnlyList<TextPart> Text => text;

    public bool HasDetails => this.Details.Count > 0;

    private static IReadOnlyList<TextPart> Mark(IReadOnlyList<string> lines, HashSet<string> others) =>
        [.. lines.Select((line, index) => new TextPart(index == 0 ? line : $"\n{line}", !others.Contains(line)))];

    private static IEnumerable<string> DetailsOf(Note note)
    {
        if (note.Source is { } source)
        {
            yield return string.Join(" · ", new[] { source.Medium, source.Author, source.Year }.Where(detail => detail.Length > 0));
        }

        foreach (var link in note.Links)
        {
            var reason = link.Reason.Length > 0 ? $" ({link.Reason})" : string.Empty;
            yield return $"{Texts.Get($"link.{link.Kind}")}: {link.Text}{reason}";
        }
    }
}
