using System.Text.RegularExpressions;
using DiffPlex;

namespace Kram.Core.Foundation.Merging;

// A paragraph is one long line, so comparing by lines would turn every second change into a conflict.
// The space between two sentences belongs to neither, or a sentence added at the end would change the one before.
internal sealed partial class SentenceChunker : IChunker
{
    public static SentenceChunker Instance { get; } = new();

    public IReadOnlyList<string> Chunk(string text) => [.. SentencePattern().Matches(text).Select(match => match.Value)];

    [GeneratedRegex(@"\n|[ \t]+|[^\n]+?(?:[.!?:;]+(?=[ \t])|(?=\n)|$)")]
    private static partial Regex SentencePattern();
}
