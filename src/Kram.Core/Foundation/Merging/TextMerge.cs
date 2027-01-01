using System.Text;
using DiffPlex;

namespace Kram.Core.Foundation.Merging;

// Puts two versions of a text together by comparing both with the last one they had in common.
// DiffPlex only compares here: its own three-way merge drops a change when two of them overlap.
public static class TextMerge
{
    public static MergedText Combine(string before, string mine, string theirs)
    {
        var pieces = SentenceChunker.Instance.Chunk(before);
        var changes = Find(before, mine, isMine: true).Concat(Find(before, theirs, isMine: false)).OrderBy(change => change.Start).ThenBy(change => change.End).ToList();
        var (withMine, withTheirs) = (new StringBuilder(), new StringBuilder());
        var isConflict = false;
        var place = 0;
        for (var index = 0; index < changes.Count;)
        {
            var (start, end) = (changes[index].Start, changes[index].End);
            var touching = new List<Change>();
            while (index < changes.Count && (touching.Count == 0 || Touches(changes[index], start, end)))
            {
                touching.Add(changes[index]);
                end = Math.Max(end, changes[index].End);
                index++;
            }

            var unchanged = Join(pieces, place, start);
            var (here, there) = Settle(pieces, start, end, touching);
            isConflict |= here != there;
            withMine.Append(unchanged).Append(here);
            withTheirs.Append(unchanged).Append(there);
            place = end;
        }

        var rest = Join(pieces, place, pieces.Count);
        return new MergedText(withMine.Append(rest).ToString(), withTheirs.Append(rest).ToString(), isConflict);
    }

    // Two insertions at the same place belong together as well, although neither replaces anything.
    private static bool Touches(Change change, int start, int end) => change.Start < end || change.Start == start;

    private static (string Mine, string Theirs) Settle(IReadOnlyList<string> pieces, int start, int end, List<Change> changes)
    {
        var mine = Apply(pieces, start, end, changes.Where(change => change.IsMine));
        var theirs = Apply(pieces, start, end, changes.Where(change => !change.IsMine));
        if (changes.TrueForAll(change => change.IsMine))
        {
            return (mine, mine);
        }

        return changes.Exists(change => change.IsMine) ? (mine, theirs) : (theirs, theirs);
    }

    private static string Apply(IReadOnlyList<string> pieces, int start, int end, IEnumerable<Change> changes)
    {
        var text = new StringBuilder();
        var place = start;
        foreach (var change in changes)
        {
            text.Append(Join(pieces, place, change.Start)).Append(change.Text);
            place = change.End;
        }

        return text.Append(Join(pieces, place, end)).ToString();
    }

    private static IEnumerable<Change> Find(string before, string version, bool isMine)
    {
        var comparison = Differ.Instance.CreateDiffs(before, version, ignoreWhiteSpace: false, ignoreCase: false, SentenceChunker.Instance);
        return comparison.DiffBlocks.Select(block => new Change(
            isMine,
            block.DeleteStartA,
            block.DeleteStartA + block.DeleteCountA,
            Join(comparison.PiecesNew, block.InsertStartB, block.InsertStartB + block.InsertCountB)));
    }

    private static string Join(IReadOnlyList<string> pieces, int start, int end) => string.Concat(pieces.Skip(start).Take(end - start));

    private sealed record Change(bool IsMine, int Start, int End, string Text);
}
