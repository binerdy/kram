using Kram.App.Settings;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;
using Kram.Core.Links;
using Kram.Core.Models;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Core.Tidying;

namespace Kram.App.Frame;

// Everything that is readable while Kram is open.
public sealed class OpenKram : IDisposable
{
    private readonly ModelDesk models;
    private readonly SettingsFile settings;
    private readonly string waitingPath;
    private readonly SealedFolder meanings;
    private readonly WordComparer words = new();
    private (string Model, MeaningComparer Comparer)? meaning;

    public OpenKram(string folder, SealingKey key, SettingsFile settings, ModelDesk models, TimeProvider time)
    {
        SealedFolder In(string name) => new(Path.Combine(folder, name), key.For(name));

        this.Key = key;
        this.models = models;
        this.settings = settings;
        this.waitingPath = Path.Combine(folder, WaitingFile);
        this.meanings = In("meanings");
        var notes = In("notes");
        var cards = In("cards");
        this.Notebook = new Notebook(notes, time);
        this.Cards = new CardBox(cards, time);
        this.Damaged = notes.Damaged + cards.Damaged;
        this.Plan = new StudyPlan(this.Cards, new AnswerLog(In("answers"), settings.Current.DeviceId), time);
        this.Web = new LinkWeb(this.Notebook.All);
        this.Notebook.Changed += (_, _) => this.Web = new LinkWeb(this.Notebook.All);
        this.Cards.Changed += (_, _) => this.NoteWaiting();
        this.NoteWaiting();
    }

    public event EventHandler? WaitingChanged;

    public static string WaitingFile => "waiting.json";

    public SealingKey Key { get; }

    public Notebook Notebook { get; }

    public CardBox Cards { get; }

    public StudyPlan Plan { get; }

    public LinkWeb Web { get; private set; }

    public int Damaged { get; }

    public IReadOnlyList<Flashcard> Today => this.Plan.ForToday(this.settings.Current.DailyCards);

    public void NoteWaiting()
    {
        this.Plan.Forecast(this.settings.Current.DailyCards).Write(this.waitingPath);
        this.WaitingChanged?.Invoke(this, EventArgs.Empty);
    }

    // By meaning if a model can compare, otherwise by words.
    public async Task<IReadOnlyList<CloseNote>> FindCloseAsync(Note note, CancellationToken cancellation)
    {
        IReadOnlyCollection<Note> all = [.. this.Notebook.All];
        if (this.models.Comparer is { } model)
        {
            try
            {
                if (this.meaning?.Model != model)
                {
                    this.meaning = (model, new MeaningComparer(this.models.Ollama, model, this.meanings));
                }

                return await this.meaning.Value.Comparer.FindCloseAsync(note, all, cancellation);
            }
            catch (ModelException)
            {
                // Ollama was closed in the meantime. Words still work.
            }
        }

        return await this.words.FindCloseAsync(note, all, cancellation);
    }

    public void Delete(string noteId)
    {
        foreach (var card in this.Cards.Of(noteId))
        {
            this.Cards.Delete(card.Id);
        }

        this.meanings.Delete(noteId);
        this.Notebook.Delete(noteId);
    }

    public Note Join(string from, string into)
    {
        this.Cards.Move(from, into);
        this.meanings.Delete(from);
        return this.Notebook.Join(from, into);
    }

    public void Dispose() => this.Key.Dispose();
}
