using System.Text;

namespace Kram.Core.Foundation.Texts;

// Markdown with a few lines of facts on top, the way many programs write them ("front matter").
public sealed record HeadedText(IReadOnlyDictionary<string, string> Facts, string Text)
{
    private const string Border = "---";

    public static HeadedText Read(string content)
    {
        var lines = content.ReplaceLineEndings("\n").Split('\n');
        var end = lines[0] == Border ? Array.IndexOf(lines, Border, 1) : -1;
        if (end < 0)
        {
            return new HeadedText(new Dictionary<string, string>(), string.Join('\n', lines).Trim('\n'));
        }

        var facts = new Dictionary<string, string>();
        foreach (var line in lines[1..end])
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                facts[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
        }

        return new HeadedText(facts, string.Join('\n', lines[(end + 1)..]).Trim('\n'));
    }

    public string Get(string fact) => this.Facts.GetValueOrDefault(fact, string.Empty);

    public string Print()
    {
        var print = new StringBuilder().Append(Border).Append('\n');
        foreach (var (fact, value) in this.Facts.Where(fact => fact.Value.Length > 0))
        {
            print.Append(fact).Append(": ").Append(value.ReplaceLineEndings(" ")).Append('\n');
        }

        return print.Append(Border).Append("\n\n").Append(this.Text).Append('\n').ToString();
    }
}
