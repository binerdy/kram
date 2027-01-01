using DiffPlex;
using DiffPlex.Model;

namespace Kram.Core.Foundation.Merging;

// Two versions of a text next to each other.
public static class TextComparison
{
    public static (IReadOnlyList<TextPart> One, IReadOnlyList<TextPart> Other) Mark(string one, string other)
    {
        var comparison = Compare(one, other);
        return (
            Mark(comparison.PiecesOld, comparison.DiffBlocks.Select(block => (block.DeleteStartA, block.DeleteCountA))),
            Mark(comparison.PiecesNew, comparison.DiffBlocks.Select(block => (block.InsertStartB, block.InsertCountB))));
    }

    // What both share stands there once. Where they differ, first the one and then the other.
    public static string KeepBoth(string one, string other)
    {
        var comparison = Compare(one, other);
        var pieces = new List<string>();
        var place = 0;
        foreach (var block in comparison.DiffBlocks)
        {
            var end = block.DeleteStartA + block.DeleteCountA;
            pieces.AddRange(comparison.PiecesOld.Skip(place).Take(end - place));
            if (block.DeleteCountA > 0 && block.InsertCountB > 0 && !char.IsWhiteSpace(pieces[^1][^1]))
            {
                pieces.Add(" ");
            }

            pieces.AddRange(comparison.PiecesNew.Skip(block.InsertStartB).Take(block.InsertCountB));
            place = end;
        }

        return string.Concat(pieces.Concat(comparison.PiecesOld.Skip(place)));
    }

    private static DiffResult Compare(string one, string other) =>
        Differ.Instance.CreateDiffs(one, other, ignoreWhiteSpace: false, ignoreCase: false, SentenceChunker.Instance);

    private static List<TextPart> Mark(IReadOnlyList<string> pieces, IEnumerable<(int Start, int Count)> differences)
    {
        var parts = new List<TextPart>();
        var place = 0;
        foreach (var (start, count) in differences)
        {
            Add(start, isDifferent: false);
            Add(start + count, isDifferent: true);
        }

        Add(pieces.Count, isDifferent: false);
        return parts;

        void Add(int end, bool isDifferent)
        {
            if (end > place)
            {
                parts.Add(new TextPart(string.Concat(pieces.Skip(place).Take(end - place)), isDifferent));
                place = end;
            }
        }
    }
}
