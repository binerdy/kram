using System.Text.RegularExpressions;

namespace Kram.Core.Foundation.Texts;

// Tags are ordinary words in the text: "#exam". A sign within a word, an address or code is none.
public static partial class HashTag
{
    public const string Pattern = @"(?<![^\s(*])#(?<tag>[\p{N}_/-]*\p{L}[\p{L}\p{M}\p{N}_/-]*)";

    public static IReadOnlyList<string> ReadAll(string text) => text.Contains('#', StringComparison.Ordinal)
        ? [.. TagPattern().Matches(OtherPattern().Replace(text, ".")).Select(match => match.Groups["tag"].Value).Distinct(StringComparer.CurrentCultureIgnoreCase)]
        : [];

    [GeneratedRegex(Pattern)]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"^```[\s\S]*?(?:^```|\z)|`[^`\n]+`|\[(?:\\.|[^\]\\])*\]\([^)\s]+\)", RegexOptions.Multiline)]
    private static partial Regex OtherPattern();
}
