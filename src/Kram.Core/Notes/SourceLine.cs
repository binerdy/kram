using System.Text.RegularExpressions;

namespace Kram.Core.Notes;

// Where a thought comes from, in the person's own words: "Source: book, Introduction to Logic, Irving Copi, 1953".
public static partial class SourceLine
{
    public static IEnumerable<string> ReadAll(string text) => LinePattern().Matches(text).Select(match => match.Groups["source"].Value);

    public static bool IsAt(string text, int position) => StartPattern().IsMatch(text[..position]);

    [GeneratedRegex(@"^[ \t]*(?:sources?|quellen?):[ \t]*(?<source>\S.*?)\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex LinePattern();

    [GeneratedRegex(@"^[ \t]*(?:sources?|quellen?):[^\n]*\z", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex StartPattern();
}
