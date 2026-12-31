using Kram.Core.Notes;

namespace Kram.App.Notes;

public static class NoteSearch
{
    // Every word must occur somewhere. Notes whose name fits come first; without words, the ones changed last.
    public static IReadOnlyList<Note> Find(IEnumerable<Note> notes, string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        static bool Has(string where, string word) => where.Contains(word, StringComparison.CurrentCultureIgnoreCase);
        static string NamesOf(Note note) => string.Join(' ', note.FormerNames.Append(note.Name));
        static string AllOf(Note note) => $"{NamesOf(note)} {note.Source?.Author} {note.Source?.Medium} {note.Source?.Year} {note.Text}";

        return words.Length == 0
            ? [.. notes.OrderByDescending(note => note.Changed)]
            : [.. notes
                .Where(note => words.All(word => Has(AllOf(note), word)))
                .OrderByDescending(note => note.Name.StartsWith(text.Trim(), StringComparison.CurrentCultureIgnoreCase))
                .ThenByDescending(note => words.All(word => Has(NamesOf(note), word)))
                .ThenBy(note => note.Name, StringComparer.CurrentCultureIgnoreCase)];
    }
}
