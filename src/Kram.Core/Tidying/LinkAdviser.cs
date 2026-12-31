using Kram.Core.Links;
using Kram.Core.Models;
using Kram.Core.Notes;

namespace Kram.Core.Tidying;

// Lets a model propose how a note belongs to others. Whoever wrote the note decides.
public sealed class LinkAdviser(Ollama ollama, string model)
{
    private const int LongestText = 6000;
    private const int LongestExcerpt = 200;

    private const string Task = """
        You help a person link notes in their personal knowledge base. You get one note and a numbered list of other notes.
        Name only the notes that clearly belong to the note. It is fine to name none. For each give the number, the relation and a reason.
        Relations, always read from the note towards the other one:
        - BuildsOn: the note needs the other one as its foundation.
        - PartOf: the note is a kind of, an example of or a part of the other one, which is the bigger whole.
        - Contradicts: both cannot be true.
        - ComesFrom: the other one is the book, film or course where the note was learned.
        - Related: they belong together in another way.
        The reason has at most twelve words and is written in the language of the note.
        """;

    public async Task<IReadOnlyList<LinkIdea>> SuggestAsync(Note note, IReadOnlyList<Note> candidates, LinkWeb web, CancellationToken cancellation)
    {
        if (candidates.Count == 0)
        {
            return [];
        }

        var list = string.Join('\n', candidates.Select((candidate, index) => $"{index + 1}. {candidate.Name}: {Shorten(candidate.Text, LongestExcerpt)}"));
        var answer = await ollama.AskAsync<Answer>(model, Task, $"The note:\n{note.Name}\n{Shorten(note.Text, LongestText)}\n\nOther notes:\n{list}", cancellation).ConfigureAwait(false);
        return [.. answer.Links
            .Where(link => link.Number >= 1 && link.Number <= candidates.Count)
            .DistinctBy(link => link.Number)
            .Select(link => (Note: candidates[link.Number - 1], link.Relation, link.Reason))
            .Where(link => Enum.TryParse<LinkKind>(link.Relation, out var kind) && !web.WouldCircle(note.Id, kind, link.Note.Id))
            .Select(link => new LinkIdea(link.Note, Enum.Parse<LinkKind>(link.Relation), link.Reason.Trim().TrimEnd('.')))];
    }

    private static string Shorten(string text, int longest)
    {
        var plain = LinkMarkdown.WithoutIds(text).ReplaceLineEndings(" ");
        return plain[..Math.Min(plain.Length, longest)];
    }

    private sealed record Answer(IReadOnlyList<Proposal> Links);

    private sealed record Proposal(int Number, string Relation, string Reason);
}
