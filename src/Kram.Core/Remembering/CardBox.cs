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

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => this.folder.Deleted;

    public static string Print(Flashcard card)
    {
        var facts = new Dictionary<string, string>
        {
            ["note"] = card.NoteId,
            ["checked"] = UtcTime.Print(card.Checked),
        };
        return new HeadedText(facts, PrintBody(card)).Print();
    }

    public static string PrintBody(Flashcard card) => $"{QuestionTitle}{card.Question.ReplaceLineEndings("\n")}{SolutionTitle}{card.Solution.ReplaceLineEndings("\n")}";

    public static Flashcard Read(string id, string markdown)
    {
        var headed = HeadedText.Read(markdown);
        var parts = headed.Text[Math.Min(headed.Text.Length, QuestionTitle.Length)..].Split(SolutionTitle, 2);
        return new Flashcard(id, headed.Get("note"), parts[0], parts.Length > 1 ? parts[1] : string.Empty, UtcTime.Read(headed.Get("checked")));
    }

    public Flashcard? Find(string id) => this.cards.GetValueOrDefault(id);

    public IReadOnlyList<Flashcard> Of(string noteId) => [.. this.cards.Values.Where(card => card.NoteId == noteId).OrderBy(card => card.Checked).ThenBy(card => card.Id, StringComparer.Ordinal)];

    public Flashcard Add(string noteId, CardDraft draft, string? id = null) =>
        this.Keep(new Flashcard(id ?? ReadableId.Create("card", "card", this.cards.ContainsKey), noteId, draft.Question.Trim(), draft.Solution.Trim(), this.time.GetUtcNow()));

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
        this.TakeOverDeletion(id);
        this.Announce();
    }

    // From another device. Whoever takes over many at once announces them at the end.
    public void TakeOver(Flashcard card)
    {
        this.folder.Write(card.Id, Print(card));
        this.cards[card.Id] = card;
    }

    public void TakeOverDeletion(string id)
    {
        this.folder.Delete(id);
        this.cards.Remove(id);
    }

    public void NoteDeletion(string id, IEnumerable<string> marks) => this.folder.NoteDeletion(id, marks);

    public void Announce() => this.Changed?.Invoke(this, EventArgs.Empty);

    private Flashcard Keep(Flashcard card)
    {
        this.TakeOver(card);
        this.Announce();
        return card;
    }
}
