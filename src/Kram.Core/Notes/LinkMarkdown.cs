using System.Text.RegularExpressions;

namespace Kram.Core.Notes;

// Links between notes are ordinary Markdown: [text](id.md).
public static partial class LinkMarkdown
{
    private const string Because = ", because ";

    private static readonly Dictionary<LinkKind, string> Words = new()
    {
        [LinkKind.BuildsOn] = "builds on",
        [LinkKind.PartOf] = "part of",
        [LinkKind.Contradicts] = "contradicts",
        [LinkKind.ComesFrom] = "comes from",
        [LinkKind.Related] = "related",
    };

    public static string Print(string text, string id) => $"[{BracketPattern().Replace(text.ReplaceLineEndings(" "), @"\$0")}]({id}.md)";

    public static string Print(Link link)
    {
        var reason = link.Reason.Length > 0 ? Because + link.Reason.ReplaceLineEndings(" ") : string.Empty;
        return $"- {Words[link.Kind]}: {Print(link.Text, link.To)}{reason}";
    }

    public static Link? Read(string line)
    {
        var match = LinePattern().Match(line);
        var kind = Words.FirstOrDefault(word => word.Value == match.Groups["kind"].Value);
        return match.Success && kind.Value is not null
            ? new Link(kind.Key, match.Groups["id"].Value, Plain(match.Groups["text"].Value), match.Groups["reason"].Value)
            : null;
    }

    public static IEnumerable<string> MentionedIn(string text) => MentionPattern().Matches(text).Select(match => match.Groups["id"].Value).Distinct();

    public static string Redirect(string text, string from, string to) =>
        MentionPattern().Replace(text, match => match.Groups["id"].Value == from ? $"[{match.Groups["text"].Value}]({to}.md)" : match.Value);

    // The text without the ids, for people and models that only need the words.
    public static string WithoutIds(string text) => MentionPattern().Replace(text, match => Plain(match.Groups["text"].Value));

    private static string Plain(string text) => EscapedPattern().Replace(text, "$1");

    [GeneratedRegex(@"[\[\]\\]")]
    private static partial Regex BracketPattern();

    [GeneratedRegex(@"\\([\[\]\\])")]
    private static partial Regex EscapedPattern();

    [GeneratedRegex(@"\[(?<text>(?:\\.|[^\]\\])*)\]\((?<id>[a-z0-9-]+)\.md\)")]
    private static partial Regex MentionPattern();

    [GeneratedRegex(@"^- (?<kind>[a-z ]+): \[(?<text>(?:\\.|[^\]\\])*)\]\((?<id>[a-z0-9-]+)\.md\)(?:, because (?<reason>.*))?$")]
    private static partial Regex LinePattern();
}
