using Kram.Core.Foundation.Texts;
using Kram.Core.Models;
using Kram.Core.Notes;

namespace Kram.Core.Tidying;

// Points out thoughts in a long text that deserve a note of their own.
public sealed class ThoughtFinder(Ollama ollama, string model)
{
    private const int LongestPiece = 8000;

    private const string Task = """
        You get a text that a person wrote, often the summary of a book or a film. Find the thoughts in it that are worth a note of their own:
        ideas that also make sense outside of this text. Skip the plot and details. At most six, and it is fine to find none.
        For each give a short name of two to six words in the language of the text, and copy the one passage it comes from, word for word.
        """;

    public async Task<IReadOnlyList<FoundThought>> FindAsync(Note note, CancellationToken cancellation)
    {
        var found = new List<FoundThought>();
        var text = LinkMarkdown.WithoutIds(note.Text);
        foreach (var piece in TextPieces.Cut(text, LongestPiece))
        {
            var answer = await ollama.AskAsync<Answer>(model, Task, piece, cancellation).ConfigureAwait(false);
            found.AddRange(answer.Thoughts.Where(thought => thought.Name.Length > 0 && text.Contains(thought.Passage, StringComparison.OrdinalIgnoreCase)));
        }

        return [.. found.DistinctBy(thought => thought.Name)];
    }

    private sealed record Answer(IReadOnlyList<FoundThought> Thoughts);
}
