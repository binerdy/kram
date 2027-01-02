using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Chess;
using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.App.Frame;
using Kram.App.Remembering;
using Kram.App.Settings;
using Kram.Core.Chess;
using Kram.Core.Links;
using Kram.Core.Notes;
using Kram.Core.Tidying;

namespace Kram.App.Notes;

public sealed partial class NoteReader : ObservableObject
{
    private const int MostClose = 5;
    private const int MostCandidates = 30;

    public NoteReader(NotesPage page, Note note)
    {
        this.Page = page;
        this.Note = note;
        this.Cards = new NoteCards(page.Workspace, note);
        this.Draw();
        this.LookForCloseNotesTask = this.LookForCloseNotesAsync();
    }

    public Workspace Workspace => this.Page.Workspace;

    public NotesPage Page { get; }

    public NoteCards Cards { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(Facts), nameof(ChangedAt), nameof(Description), nameof(Detail), nameof(FormerNames), nameof(Blocks), nameof(HasText))]
    public partial Note Note { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<GameViewer> Games { get; private set; } = [];

    // Null if neither this note nor one beneath it has a game.
    [ObservableProperty]
    public partial PracticeOffer? Practice { get; private set; }

    [ObservableProperty]
    public partial NoteMap Map { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasClose))]
    public partial IReadOnlyList<CloseNote> Close { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLinking))]
    public partial LinkForm? Form { get; private set; }

    public ObservableCollection<IdeaRow> Ideas { get; } = [];

    public ObservableCollection<FoundThought> Thoughts { get; } = [];

    public string Name => new NoteItem(this.Note).Name;

    public string Facts => $"{KindWords.NameOf(this.Note.Kind)} · {Texts.Format("note.changed", Texts.Ago(this.Note.Changed))}";

    public string ChangedAt => this.Note.Changed.ToLocalTime().ToString("f", Texts.Culture);

    public string Description => this.Note.Description;

    public string Detail => this.Note.Source.ToString();

    public string FormerNames => this.Note.FormerNames.Count > 0 ? Texts.Format("note.formerNames", string.Join(", ", this.Note.FormerNames)) : string.Empty;

    public IReadOnlyList<Block> Blocks => LinkWords.Resolve(MarkdownReader.Read(ChessNotes.WithoutGames(this.Note.Text)), this.Workspace.Open.Notebook);

    public bool IsToDecide => this.Workspace.Open.ToDecide.Any(version => version.NoteId == this.Note.Id);

    public bool HasText => this.Note.Text.Length > 0;

    public bool HasClose => this.Close.Count > 0;

    public bool IsLinking => this.Form is not null;

    public bool CanUseModel => this.Workspace.Models.CanWrite;

    public bool CanSetUpModel => !this.CanUseModel && !this.Workspace.Platform.IsPhone;

    internal Task LookForCloseNotesTask { get; private set; }

    public void LinkTo(Note other, LinkKind kind, string reason)
    {
        if (this.Workspace.Open.Web.WouldCircle(this.Note.Id, kind, other.Id))
        {
            this.Workspace.Activity.Warn(Texts.Format("link.circle", other.Name, this.Name));
            return;
        }

        this.Keep(this.Note.LinkTo(new Link(kind, other.Id, other.Name, reason)));
        this.Form = null;
    }

    public void Save()
    {
        foreach (var game in this.Games)
        {
            game.Keep();
        }
    }

    // The note, its links or its cards may have changed on another device. What the person is doing here stays.
    public void Renew(Note note)
    {
        if (!ReferenceEquals(note, this.Note))
        {
            this.Note = note;
            this.LookForCloseNotesTask = this.LookForCloseNotesAsync();
        }

        this.Draw();
        this.Cards.List();
        this.OnPropertyChanged(nameof(this.IsToDecide));
    }

    private static bool Is(LinkKind kind, Side side) => side switch
    {
        Side.PartOf or Side.Contains => kind == LinkKind.PartOf,
        Side.BuildsOn or Side.BasisFor => kind == LinkKind.BuildsOn,
        Side.Contradicts => kind == LinkKind.Contradicts,
        Side.ComesFrom or Side.LearnedHere => kind == LinkKind.ComesFrom,
        _ => kind == LinkKind.Related,
    };

    // A board stays where the person left it, whatever else changes in the note.
    partial void OnNoteChanged(Note value)
    {
        var texts = ChessNotes.GamesIn(value.Text);
        this.Games = [.. texts.Select((text, index) => index < this.Games.Count ? this.Renew(this.Games[index], text) : this.View(text))];
    }

    private GameViewer View(string game) => new(game, (before, after) => this.Keep(this.Note with { Text = this.Note.Text.Replace(before, after, StringComparison.Ordinal) }));

    private GameViewer Renew(GameViewer known, string text)
    {
        if (known.Text == text)
        {
            return known;
        }

        var viewer = this.View(text);
        viewer.GoTo(known);
        return viewer;
    }

    [RelayCommand]
    private void Open(string id) => this.Page.Show(id);

    [RelayCommand]
    private void Compare() => this.Page.Compare(this.Note.Id);

    [RelayCommand]
    private void SetUpModel() => this.Workspace.Navigator.Start(new SettingsPage(this.Workspace));

    [RelayCommand]
    private void Edit() => this.Page.Edit(this.Note);

    [RelayCommand]
    private void StartLinking() => this.Form = this.Form is null ? new LinkForm(this) : null;

    // The link is written down in one of the two notes, so it has to be removed there.
    [RelayCommand]
    private void Unlink(Neighbour neighbour)
    {
        var owner = neighbour.Link is not null ? this.Note : neighbour.Note;
        var other = neighbour.Link is not null ? neighbour.Note.Id : this.Note.Id;
        var links = owner.Links.Where(link => link.To == other && Is(link.Kind, neighbour.Side)).ToList();
        if (links.Count == 0)
        {
            this.Workspace.Activity.Tell(Texts.Get("link.inText"));
            return;
        }

        var changed = links.Aggregate(owner, (note, link) => note.Unlink(link));
        if (owner.Id == this.Note.Id)
        {
            this.Keep(changed);
        }
        else
        {
            this.Workspace.Open.Notebook.Save(changed);
            this.Draw();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        var neighbours = this.Workspace.Open.Web.Around(this.Note.Id).Count;
        var cards = this.Workspace.Open.Cards.Of(this.Note.Id).Count;
        var question = new Question { Title = Texts.Format("note.deleteTitle", this.Name), Message = Texts.Format("note.deleteHelp", neighbours, cards), Accept = Texts.Get("delete"), IsDestructive = true };
        if (await this.Workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            this.Workspace.Open.Delete(this.Note.Id);
            this.Page.ShowNothing();
        }
    }

    [RelayCommand]
    private void LinkClose(CloseNote close)
    {
        this.Form = new LinkForm(this) { Search = close.Note.Name };
        this.Form.Target = this.Form.Targets.FirstOrDefault(target => target.Id == close.Note.Id);
    }

    [RelayCommand]
    private Task JoinAsync(CloseNote close) => NoteJoin.AskAsync(this.Page, this.Note, close.Note);

    [RelayCommand]
    private Task SuggestLinksAsync() => this.Workspace.Activity.RunAsync("model.links", async cancellation =>
    {
        await this.LookForCloseNotesTask;
        var linked = this.Workspace.Open.Web.Around(this.Note.Id).Select(neighbour => neighbour.Note.Id).ToHashSet();
        var candidates = this.Close.Select(close => close.Note)
            .Concat(this.Workspace.Open.Notebook.All.OrderByDescending(note => note.Changed))
            .Where(note => note.Id != this.Note.Id && !linked.Contains(note.Id))
            .DistinctBy(note => note.Id)
            .Take(MostCandidates)
            .ToList();
        var ideas = await new LinkAdviser(this.Workspace.Models.Llama).SuggestAsync(this.Note, candidates, this.Workspace.Open.Web, cancellation);
        this.Ideas.Clear();
        foreach (var idea in ideas)
        {
            this.Ideas.Add(new IdeaRow(idea));
        }

        if (ideas.Count == 0)
        {
            this.Workspace.Activity.Tell(Texts.Get("model.noLinks"));
        }
    });

    [RelayCommand]
    private void AcceptIdea(IdeaRow row)
    {
        this.Ideas.Remove(row);
        this.LinkTo(row.Idea.Note, row.Idea.Kind, row.Idea.Reason);
    }

    [RelayCommand]
    private void RefuseIdea(IdeaRow row) => this.Ideas.Remove(row);

    [RelayCommand]
    private Task FindThoughtsAsync() => this.Workspace.Activity.RunAsync("model.thoughts", async cancellation =>
    {
        var found = await new ThoughtFinder(this.Workspace.Models.Llama).FindAsync(this.Note, cancellation);
        this.Thoughts.Clear();
        foreach (var thought in found)
        {
            this.Thoughts.Add(thought);
        }

        if (found.Count == 0)
        {
            this.Workspace.Activity.Tell(Texts.Get("model.noThoughts"));
        }
    });

    // The passage stands there as a quote. The thought itself is still for the person to write.
    [RelayCommand]
    private void WriteThought(FoundThought thought) => this.Page.Edit(new Note
    {
        Name = thought.Name,
        Text = $"> {thought.Passage.ReplaceLineEndings(" ")}\n\n",
        Links = [new Link(this.Note.Kind == NoteKind.Source || SourceLine.ReadAll(this.Note.Text).Any() ? LinkKind.ComesFrom : LinkKind.Related, this.Note.Id, this.Note.Name)],
    });

    private void Keep(Note changed)
    {
        this.Note = this.Workspace.Open.Notebook.Save(changed);
        this.Draw();
        this.LookForCloseNotesTask = this.LookForCloseNotesAsync();
    }

    private void Draw()
    {
        this.Map = NoteMap.Draw(this.Name, this.Workspace.Open.Web.Around(this.Note.Id));
        var hasGames = this.Games.Count > 0 || this.NotesBeneath().Any(note => ChessNotes.GamesIn(note.Text).Count > 0);
        if (hasGames != (this.Practice is not null))
        {
            this.Practice = hasGames ? this.OfferPractice() : null;
        }
    }

    private PracticeOffer OfferPractice()
    {
        var offer = new PracticeOffer(this.Workspace, this.ReadGames);
        offer.PropertyChanged += (_, _) => this.TurnBoards(offer.IsBlack);
        this.TurnBoards(offer.IsBlack);
        return offer;
    }

    private void TurnBoards(bool isFlipped)
    {
        foreach (var game in this.Games)
        {
            game.IsFlipped = isFlipped;
        }
    }

    // The games of this note are open already, and reading a large one again takes a while.
    private IEnumerable<NoteGame> ReadGames() =>
        this.Games.Select(viewer => viewer.Game).OfType<ChessGame>().Select(game => new NoteGame(this.Note.Id, game)).Concat(this.NotesBeneath().SelectMany(ChessNotes.ReadGames));

    private IEnumerable<Note> NotesBeneath() =>
        this.Workspace.Open.Web.Beneath(this.Note.Id).Where(id => id != this.Note.Id).Select(this.Workspace.Open.Notebook.Find).OfType<Note>();

    private async Task LookForCloseNotesAsync()
    {
        var close = await this.Workspace.Open.FindCloseAsync(this.Note, CancellationToken.None);
        if (this.Workspace.IsOpen)
        {
            var linked = this.Workspace.Open.Web.Around(this.Note.Id).Select(neighbour => neighbour.Note.Id).ToHashSet();
            this.Close = [.. close.Where(other => !linked.Contains(other.Note.Id)).Take(MostClose)];
        }
    }
}
