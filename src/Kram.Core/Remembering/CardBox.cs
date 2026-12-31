using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Remembering;

public sealed class CardBox
{
    private const string QuestionTitle = "## Question\n\n";
    private const string SolutionTitle = "\n\n## Answer\n\n";

    private readonly SealedFolder folder;
    private readonly TimeProvider time;
    private readonly Dictionary<string, Flashcard> cards;

    public CardBox(SealedFolder folder, TimeProvider time)
    {
        this.folder = folder;
        this.time = time;
        this.cards = folder.ReadAll().ToDictionary(stored => stored.Name, stored => Read(stored.Name, stored.Text));
    }

    public event EventHandler? Changed;

    public IReadOnlyCollection<Flashcard> All => this.cards.Values;

    public static string Print(Flashcard card)
    {
        var facts = new Dictionary<string, string>
        {
            ["note"] = card.NoteId,
            ["checked"] = UtcTime.Print(card.Checked),
        };
        return new HeadedText(facts, $"{QuestionTitle}{card.Question.ReplaceLineEndings("\n")}{SolutionTitle}{card.Solution.ReplaceLineEndings("\n")}").Print();
    }

    public IReadOnlyList<Flashcard> Of(string noteId) => [.. this.cards.Values.Where(card => card.NoteId == noteId).OrderBy(card => card.Checked).ThenBy(card => card.Id, StringComparer.Ordinal)];

    public Flashcard Add(string noteId, CardDraft draft) =>
        this.Keep(new Flashcard(ReadableId.Create("card", "card", this.cards.ContainsKey), noteId, draft.Question.Trim(), draft.Solution.Trim(), this.time.GetUtcNow()));

    public Flashcard Change(Flashcard card, CardDraft draft) =>
        this.Keep(card with { Question = draft.Question.Trim(), Solution = draft.Solution.Trim(), Checked = this.time.GetUtcNow() });

    public void Move(string fromNote, string toNote)
    {
        foreach (var card in this.Of(fromNote))
        {
            this.Keep(card with { NoteId = toNote });
        }
    }

    public void Delete(string id)
    {
        this.folder.Delete(id);
        this.cards.Remove(id);
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Flashcard Read(string id, string markdown)
    {
        var headed = HeadedText.Read(markdown);
        var parts = headed.Text[Math.Min(headed.Text.Length, QuestionTitle.Length)..].Split(SolutionTitle, 2);
        return new Flashcard(id, headed.Get("note"), parts[0], parts.Length > 1 ? parts[1] : string.Empty, UtcTime.Read(headed.Get("checked")));
    }

    private Flashcard Keep(Flashcard card)
    {
        this.folder.Write(card.Id, Print(card));
        this.cards[card.Id] = card;
        this.Changed?.Invoke(this, EventArgs.Empty);
        return card;
    }
}
