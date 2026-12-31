using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Storage;
using Kram.Core.Models;
using Kram.Core.Notes;

namespace Kram.Core.Tidying;

// Compares what notes mean, also across languages. Measuring takes time, so the results are kept until a note changes.
public sealed class MeaningComparer(LlamaCpp llama, SealedFolder folder) : INoteComparer
{
    private const int LongestText = 4000;
    private const int AtOnce = 16;
    private const double LeastCloseness = 0.5;

    private readonly Dictionary<string, Measure> known = folder.ReadAll().Select(stored => (stored.Name, Measure: Measure.Read(stored.Text))).ToDictionary(stored => stored.Name, stored => stored.Measure);

    public async Task<IReadOnlyList<CloseNote>> FindCloseAsync(Note note, IReadOnlyCollection<Note> all, CancellationToken cancellation)
    {
        var others = all.Where(other => other.Id != note.Id).ToList();
        foreach (var missing in others.Where(other => this.Recall(other) is null).Chunk(AtOnce))
        {
            var measured = await llama.MeasureAsync([.. missing.Select(TextOf)], cancellation).ConfigureAwait(false);
            foreach (var (other, numbers) in missing.Zip(measured))
            {
                this.Remember(other, numbers);
            }
        }

        var wanted = this.Recall(note) ?? (await llama.MeasureAsync([TextOf(note)], cancellation).ConfigureAwait(false))[0];
        return [.. others
            .Select(other => new CloseNote(other, CosineOf(wanted.Span, this.Recall(other)!.Value.Span)))
            .Where(close => close.Closeness >= LeastCloseness)
            .OrderByDescending(close => close.Closeness)];
    }

    private static string TextOf(Note note)
    {
        var text = $"{note.Name}\n\n{LinkMarkdown.WithoutIds(note.Text)}";
        return text[..Math.Min(text.Length, LongestText)];
    }

    private static double CosineOf(ReadOnlySpan<float> one, ReadOnlySpan<float> other)
    {
        double shared = 0, ofOne = 0, ofOther = 0;
        for (var index = 0; index < Math.Min(one.Length, other.Length); index++)
        {
            shared += one[index] * other[index];
            ofOne += one[index] * one[index];
            ofOther += other[index] * other[index];
        }

        return shared / Math.Max(double.Epsilon, Math.Sqrt(ofOne * ofOther));
    }

    private static string MarkOf(Note note) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{ModelCatalog.Current.Comparer.File.Sha256}\n{TextOf(note)}")));

    // Without the type, null would turn into an empty array of numbers.
    private ReadOnlyMemory<float>? Recall(Note note) =>
        this.known.GetValueOrDefault(note.Id) is { } measure && measure.Mark == MarkOf(note) ? measure.Numbers : default(ReadOnlyMemory<float>?);

    private void Remember(Note note, float[] numbers)
    {
        var measure = new Measure(MarkOf(note), numbers);
        this.known[note.Id] = measure;
        folder.Write(note.Id, measure.Print());
    }

    private sealed record Measure(string Mark, ReadOnlyMemory<float> Numbers)
    {
        public static Measure Read(string text)
        {
            var parts = text.Split(' ');
            return new Measure(parts[0], MemoryMarshal.Cast<byte, float>(Convert.FromBase64String(parts[1])).ToArray());
        }

        public string Print() => $"{this.Mark} {Convert.ToBase64String(MemoryMarshal.AsBytes(this.Numbers.Span))}";
    }
}
