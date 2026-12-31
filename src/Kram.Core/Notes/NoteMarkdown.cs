using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

public static class NoteMarkdown
{
    private const string TitleStart = "# ";
    private const string LinksTitle = "## Links";
    private const string FormerNamesSeparator = " | ";
    private const string Source = "source";

    public static string Print(Note note)
    {
        var facts = new Dictionary<string, string>
        {
            ["kind"] = note.Source is null ? "thought" : Source,
            ["medium"] = note.Source?.Medium ?? string.Empty,
            ["author"] = note.Source?.Author ?? string.Empty,
            ["year"] = note.Source?.Year ?? string.Empty,
            ["created"] = UtcTime.Print(note.Created),
            ["changed"] = UtcTime.Print(note.Changed),
            ["former names"] = string.Join(FormerNamesSeparator, note.FormerNames),
        };
        IEnumerable<string> parts = [TitleStart + note.Name.ReplaceLineEndings(" "), note.Text.ReplaceLineEndings("\n").Trim('\n')];
        if (note.Links.Count > 0)
        {
            parts = [.. parts, LinksTitle, string.Join('\n', note.Links.Select(LinkMarkdown.Print))];
        }

        return new HeadedText(facts, string.Join("\n\n", parts.Where(part => part.Length > 0))).Print();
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
            Text = text,
            Links = links,
            FormerNames = headed.Get("former names").Split(FormerNamesSeparator, StringSplitOptions.RemoveEmptyEntries),
            Source = headed.Get("kind") == Source ? new SourceDetails(headed.Get("medium"), headed.Get("author"), headed.Get("year")) : null,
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
