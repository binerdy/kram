using Kram.App.Extras;
using Kram.App.Notes;
using Kram.App.Settings;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;
using Kram.Core.Links;
using Kram.Core.Models;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Core.Syncing;
using Kram.Core.Syncing.Shelves;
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
    private MeaningComparer? meaning;

    public OpenKram(string folder, SealingKey key, SettingsFile settings, ModelDesk models, TimeProvider time)
    {
        SealedFolder In(string name, bool isShared = true) => new(Path.Combine(folder, name), key.For(name), isShared);

        this.Key = key;
        this.models = models;
        this.settings = settings;
        this.waitingPath = Path.Combine(folder, WaitingFile);
        this.meanings = In("meanings", isShared: false);
        var notes = In("notes");
        var cards = In("cards");
        var versions = In("versions");
        this.Notebook = new Notebook(notes, time);
        this.Cards = new CardBox(cards, time);
        this.Versions = new OtherVersions(versions);
        this.Damaged = notes.Damaged + cards.Damaged + versions.Damaged;
        this.Extras = new ExtraDesk(BuiltInExtras.All, In("extras", isShared: false), this.Notebook.All);
        this.Answers = new AnswerLog(In("answers"), settings.Current.DeviceId);
        this.Plan = new StudyPlan(this.Cards, this.Answers, time, this.Extras.CanAsk);
        this.Service = new ServiceFile(In("service", isShared: false));
        this.Folded = new FoldedTopics(In("folded", isShared: false));
        this.Devices = new DeviceList(Path.Combine(folder, "devices"), key.For("devices"));
        this.Shared = new SharedNotes([new NoteShelf(this.Notebook), new CardShelf(this.Cards), new AnswerShelf(this.Answers), new VersionShelf(this.Versions)]);
        this.Web = new LinkWeb(this.Notebook.All);
        this.Notebook.Changed += (_, _) => this.Web = new LinkWeb(this.Notebook.All);
        this.Cards.Changed += (_, _) => this.NoteWaiting();
        this.Extras.Changed += (_, _) => this.NoteWaiting();
        this.Shared.Received += (_, _) => this.NoteWaiting();
        this.Notebook.Changed += this.Announce;
        this.Cards.Changed += this.Announce;
        this.Versions.Changed += this.Announce;
        this.Answers.Changed += this.Announce;
        this.NoteWaiting();
    }

    public event EventHandler? WaitingChanged;

    // Something changed that other devices should know too.
    public event EventHandler? Changed;

    public static string WaitingFile => "waiting.json";

    public SealingKey Key { get; }

    public Notebook Notebook { get; }

    public CardBox Cards { get; }

    public OtherVersions Versions { get; }

    public DeviceList Devices { get; }

    public ServiceFile Service { get; }

    public FoldedTopics Folded { get; }

    public SharedNotes Shared { get; }

    public StudyPlan Plan { get; }

    public AnswerLog Answers { get; }

    public ExtraDesk Extras { get; }

    public LinkWeb Web { get; private set; }

    public int Damaged { get; }

    public IReadOnlyList<Flashcard> Today => this.Plan.ForToday(this.settings.Current.DailyCards);

    public IReadOnlyList<OtherVersion> ToDecide => [.. this.Versions.All.Where(version => this.Notebook.Find(version.NoteId) is not null).OrderBy(version => version.Id, StringComparer.Ordinal)];

    public void NoteWaiting()
    {
        this.Plan.Forecast(this.settings.Current.DailyCards).Write(this.waitingPath);
        this.WaitingChanged?.Invoke(this, EventArgs.Empty);
    }

    // By meaning if a model can compare, otherwise by words.
    public async Task<IReadOnlyList<CloseNote>> FindCloseAsync(Note note, CancellationToken cancellation)
    {
        IReadOnlyCollection<Note> all = [.. this.Notebook.All];
        if (this.models.CanCompare)
        {
            try
            {
                this.meaning ??= new MeaningComparer(this.models.Llama, this.meanings);
                return await this.meaning.FindCloseAsync(note, all, cancellation);
            }
            catch (ModelException)
            {
                // Words still work when the model does not.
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
        this.Versions.DeleteOf(noteId);
        this.Notebook.Delete(noteId);
    }

    public Note Join(string from, string into)
    {
        this.Cards.Move(from, into);
        this.meanings.Delete(from);
        this.Versions.Move(from, into);
        return this.Notebook.Join(from, into);
    }

    public void Dispose() => this.Key.Dispose();

    private void Announce(object? sender, EventArgs e) => this.Changed?.Invoke(this, EventArgs.Empty);
}
