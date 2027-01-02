namespace Kram.Core.Notes;

public static class NoteTags
{
    // The ones used most come first.
    public static IReadOnlyList<string> UsedIn(IEnumerable<Note> notes) =>
        [.. notes.SelectMany(note => note.Tags)
            .GroupBy(tag => tag, StringComparer.CurrentCultureIgnoreCase)
            .OrderByDescending(same => same.Count())
            .ThenBy(same => same.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(same => same.Key)];

    public static bool Has(Note note, string tag) => note.Tags.Contains(tag, StringComparer.CurrentCultureIgnoreCase);
}
