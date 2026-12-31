using System.Text.RegularExpressions;
using Kram.Core.Notes;

namespace Kram.Core.Tidying;

// Works without any model. Compares pieces of words, so "fallacy" and "fallacies" still meet; rare pieces count more.
public sealed partial class WordComparer : INoteComparer
{
    private const int PieceLength = 4;
    private const int NameWeight = 3;
    private const double LeastCloseness = 0.08;

    public Task<IReadOnlyList<CloseNote>> FindCloseAsync(Note note, IReadOnlyCollection<Note> all, CancellationToken cancellation) =>
        Task.Run<IReadOnlyList<CloseNote>>(() => Find(note, [.. all.Where(other => other.Id != note.Id)]), cancellation);

    private static List<CloseNote> Find(Note note, List<Note> others)
    {
        var counted = others.ConvertAll(other => (Note: other, Pieces: Count(other)));
        var spread = counted.SelectMany(other => other.Pieces.Keys).CountBy(piece => piece).ToDictionary();
        double Weigh(KeyValuePair<string, double> piece) => piece.Value * Math.Log(1 + ((others.Count + 1.0) / (spread.GetValueOrDefault(piece.Key) + 1)));

        var wanted = Count(note).ToDictionary(piece => piece.Key, Weigh);
        var wantedLength = LengthOf(wanted.Values);
        return [.. counted
            .Select(other =>
            {
                var weights = other.Pieces.ToDictionary(piece => piece.Key, Weigh);
                var shared = weights.Sum(piece => piece.Value * wanted.GetValueOrDefault(piece.Key));
                return new CloseNote(other.Note, shared / Math.Max(double.Epsilon, wantedLength * LengthOf(weights.Values)));
            })
            .Where(close => close.Closeness >= LeastCloseness)
            .OrderByDescending(close => close.Closeness)];
    }

    private static double LengthOf(IEnumerable<double> weights) => Math.Sqrt(weights.Sum(weight => weight * weight));

    // Long texts repeat themselves, so the tenth time says little more than the third.
    private static Dictionary<string, double> Count(Note note)
    {
        var names = string.Join(' ', Enumerable.Repeat(note.Name, NameWeight));
        return WordPattern().Matches($"{names} {LinkMarkdown.WithoutIds(note.Text)}".ToUpperInvariant())
            .SelectMany(word => Cut(word.Value))
            .CountBy(piece => piece)
            .ToDictionary(piece => piece.Key, piece => 1 + Math.Log(piece.Value));
    }

    private static IEnumerable<string> Cut(string word) => word.Length <= PieceLength
        ? [word]
        : Enumerable.Range(0, word.Length - PieceLength + 1).Select(start => word.Substring(start, PieceLength));

    [GeneratedRegex(@"[\p{L}\p{N}]{3,}")]
    private static partial Regex WordPattern();
}
