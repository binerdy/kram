using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

public static class NoteMarkdown
{
    private const string TitleStart = "# ";
    private const string LinksTitle = "## Links";
    private const string FormerNamesSeparator = " | ";

    private static readonly Dictionary<NoteKind, string> Kinds = new()
    {
        [NoteKind.Thought] = "thought",
        [NoteKind.Principle] = "principle",
        [NoteKind.Question] = "question",
        [NoteKind.HowTo] = "how-to",
        [NoteKind.Source] = "source",
    };

    public static string Print(Note note)
    {
        var facts = new Dictionary<string, string>
        {
            ["kind"] = Kinds[note.Kind],
            ["description"] = note.Description,
            ["medium"] = note.Source.Medium,
            ["author"] = note.Source.Author,
            ["year"] = note.Source.Year,
            ["created"] = UtcTime.Print(note.Created),
            ["changed"] = UtcTime.Print(note.Changed),
            ["former names"] = string.Join(FormerNamesSeparator, note.FormerNames),
        };
        return new HeadedText(facts, PrintBody(note)).Print();
    }

    public static string PrintBody(Note note)
    {
        IEnumerable<string> parts = [TitleStart + note.Name.ReplaceLineEndings(" "), note.Text.ReplaceLineEndings("\n").Trim('\n')];
        if (note.Links.Count > 0)
        {
            parts = [.. parts, LinksTitle, string.Join('\n', note.Links.Select(LinkMarkdown.Print))];
        }

        return string.Join("\n\n", parts.Where(part => part.Length > 0));
    }

    public static Note Read(string id, string markdown)
    {
        var headed = HeadedText.Read(markdown);
        var (name, rest) = SplitTitle(headed.Text);
        var (text, links) = SplitLinks(rest);
        return new Note
        {
            Id = id,
            Name = name,
            Kind = Kinds.FirstOrDefault(kind => kind.Value == headed.Get("kind")).Key,
            Description = headed.Get("description"),
            Text = text,
            Links = links,
            FormerNames = headed.Get("former names").Split(FormerNamesSeparator, StringSplitOptions.RemoveEmptyEntries),
            Source = new SourceDetails(headed.Get("medium"), headed.Get("author"), headed.Get("year")),
            Created = UtcTime.Read(headed.Get("created")),
            Changed = UtcTime.Read(headed.Get("changed")),
        };
    }

    private static (string Name, string Remainder) SplitTitle(string text)
    {
        if (!text.StartsWith(TitleStart, StringComparison.Ordinal))
        {
            return (string.Empty, text);
        }

        var lines = text.Split('\n', 2);
        return (lines[0][TitleStart.Length..], lines.Length > 1 ? lines[1].Trim('\n') : string.Empty);
    }

    // Somebody may write a chapter called "Links" too, so only a last one that holds nothing but links counts.
    private static (string Text, IReadOnlyList<Link> Links) SplitLinks(string text)
    {
        var start = text.LastIndexOf(LinksTitle, StringComparison.Ordinal);
        if (start < 0 || (start > 0 && text[start - 1] != '\n'))
        {
            return (text, []);
        }

        var lines = text[(start + LinksTitle.Length)..].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var links = lines.Select(LinkMarkdown.Read).OfType<Link>().ToList();
        return links.Count == lines.Length && links.Count > 0 ? (text[..start].TrimEnd('\n'), links) : (text, []);
    }
}
