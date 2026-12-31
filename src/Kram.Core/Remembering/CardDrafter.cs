using Kram.Core.Foundation.Texts;
using Kram.Core.Models;
using Kram.Core.Notes;

namespace Kram.Core.Remembering;

// Lets a model draft cards from a note. Nothing gets into the box before the person has checked it.
public sealed class CardDrafter(Ollama ollama, string model)
{
    private const int LongestPiece = 8000;

    private const string Task = """
        You write flashcards that help a person remember their own note for life.
        Rules:
        - Use only what the note says. Never add facts of your own.
        - One card asks for one thing. Prefer "why" and "how" to "what" when the note explains it.
        - A question makes sense on its own, months later, without the note next to it.
        - The solution is short: a few words, at most two sentences.
        - Write in the language of the note.
        - Between one and six cards, only as many as the note is worth.
        """;

    public async Task<IReadOnlyList<CardDraft>> DraftAsync(Note note, CancellationToken cancellation)
    {
        var drafts = new List<CardDraft>();
        foreach (var piece in TextPieces.Cut(LinkMarkdown.WithoutIds(note.Text), LongestPiece))
        {
            var answer = await ollama.AskAsync<Drafts>(model, Task, $"{note.Name}\n\n{piece}", cancellation).ConfigureAwait(false);
            drafts.AddRange(answer.Cards.Where(card => card.Question.Length > 0 && card.Solution.Length > 0));
        }

        return [.. drafts.DistinctBy(draft => draft.Question)];
    }

    private sealed record Drafts(IReadOnlyList<CardDraft> Cards);
}
