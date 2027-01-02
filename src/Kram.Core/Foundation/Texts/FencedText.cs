using System.Text.RegularExpressions;

namespace Kram.Core.Foundation.Texts;

// A part of a Markdown text that is written in a language of its own, between two lines of "```".
public static partial class FencedText
{
    private const string Fence = "```";

    public static string Print(string language, string content) => $"{Fence}{language}\n{content.ReplaceLineEndings("\n").Replace(Fence, "'''", StringComparison.Ordinal).Trim('\n')}\n{Fence}";

    public static IEnumerable<string> Find(string text, string language) =>
        text.Contains(Fence + language, StringComparison.Ordinal) ? BlockPattern().Matches(text).Where(match => match.Groups["language"].Value == language).Select(match => match.Groups["content"].Value) : [];

    public static string Without(string text, string language) =>
        text.Contains(Fence + language, StringComparison.Ordinal) ? BlockPattern().Replace(text, match => match.Groups["language"].Value == language ? string.Empty : match.Value).Trim('\n') : text;

    // Only the first one.
    public static string Replace(string text, string language, string content)
    {
        var place = BlockPattern().Matches(text).First(match => match.Groups["language"].Value == language);
        var end = place.Value.EndsWith('\n', StringComparison.Ordinal) ? "\n" : string.Empty;
        return $"{text[..place.Index]}{Print(language, content)}{end}{text[(place.Index + place.Length)..]}";
    }

    [GeneratedRegex(@"^```(?<language>\w*)[ \t]*\n(?<content>[\s\S]*?)\n?^```[ \t]*$\n?", RegexOptions.Multiline)]
    private static partial Regex BlockPattern();
}
