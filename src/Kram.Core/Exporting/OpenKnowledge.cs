using System.Text.RegularExpressions;
using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.Core.Exporting;

// The Open Knowledge Format (https://okf.md/spec/): every file says what it is, and an index leads to all of them.
internal static partial class OpenKnowledge
{
    private const string FormatVersion = "0.3";

    private static readonly Dictionary<NoteKind, (string Type, string Title)> Kinds = new()
    {
        [NoteKind.Thought] = ("Thought", "Thoughts"),
        [NoteKind.Principle] = ("Principle", "Principles"),
        [NoteKind.Question] = ("Question", "Questions"),
        [NoteKind.HowTo] = ("How-to", "How-tos"),
        [NoteKind.Source] = ("Source", "Sources"),
    };

    public static string Print(Note note)
    {
        var body = NoteMarkdown.PrintBody(note);
        var citations = SourceLine.ReadAll(note.Text).Select((source, index) => $"[{index + 1}] {source}").ToList();
        return Describe(note).Above(citations.Count > 0 ? $"{body}\n\n# Citations\n\n{string.Join("\n\n", citations)}" : body);
    }

    public static string Print(Flashcard card) => new YamlHeader()
        .Add("type", "Flashcard")
        .Add("title", card.Question)
        .Add("timestamp", card.Checked)
        .Above($"{CardBox.PrintBody(card)}\n\n## Note\n\n[{card.NoteId}](../{card.NoteId}.md)");

    public static string Print(OtherVersion version) => Describe(version.Note!)
        .Add("x-kram-version-of", version.NoteId)
        .Add("x-kram-written-on", version.Device)
        .Above(NoteMarkdown.PrintBody(version.Note!));

    public static string PrintIndex(IEnumerable<Note> notes)
    {
        var sections = notes.GroupBy(note => note.Kind).OrderBy(section => section.Key)
            .Select(section => $"# {Kinds[section.Key].Title}\n\n{string.Join('\n', section.OrderBy(NameOf, StringComparer.CurrentCultureIgnoreCase).Select(PrintEntry))}");
        return new YamlHeader().Add("okf_version", FormatVersion).Add("title", "Kram").Above(string.Join("\n\n", sections));
    }

    private static YamlHeader Describe(Note note) => new YamlHeader()
        .Add("type", Kinds[note.Kind].Type)
        .Add("title", NameOf(note))
        .Add("description", note.Description)
        .Add("resource", note.Kind == NoteKind.Source ? AddressPattern().Match(string.Join('\n', SourceLine.ReadAll(note.Text))).Value : string.Empty)
        .Add("tags", note.Tags)
        .Add("timestamp", note.Changed)
        .Add("x-kram-created", note.Created)
        .Add("x-kram-former-names", note.FormerNames)
        .Add("x-kram-medium", note.Source.Medium)
        .Add("x-kram-author", note.Source.Author)
        .Add("x-kram-year", note.Source.Year);

    private static string PrintEntry(Note note)
    {
        var description = note.Description.Length > 0 ? $" - {note.Description}" : string.Empty;
        return $"* {LinkMarkdown.Print(NameOf(note), note.Id)}{description}";
    }

    private static string NameOf(Note note) => note.Name.Length > 0 ? note.Name : note.Id;

    [GeneratedRegex(WebAddress.Pattern)]
    private static partial Regex AddressPattern();
}
