using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Extras;
using Kram.App.Notes;
using Kram.Core.Chess;
using Kram.Core.Notes;

namespace Kram.App.Chess;

// The games of a note on boards, and the offer to practise them together with those beneath it.
public sealed partial class NoteGames(NoteReader reader) : NotePart
{
    private Note? shown;

    [ObservableProperty]
    public partial IReadOnlyList<GameViewer> Games { get; private set; } = [];

    // Null if neither this note nor one beneath it has a game.
    [ObservableProperty]
    public partial PracticeOffer? Practice { get; private set; }

    // A board stays where the person left it, whatever else changes in the note.
    public override void Renew()
    {
        if (!ReferenceEquals(this.shown, reader.Note))
        {
            this.shown = reader.Note;
            this.Games = [.. ChessNotes.GamesIn(this.shown.Text).Select((text, index) => index < this.Games.Count ? this.Renew(this.Games[index], text) : this.View(text))];
        }

        var hasGames = this.Games.Count > 0 || this.NotesBeneath().Any(note => ChessNotes.GamesIn(note.Text).Count > 0);
        if (hasGames != (this.Practice is not null))
        {
            this.Practice = hasGames ? this.OfferPractice() : null;
        }
    }

    public override void Save()
    {
        foreach (var game in this.Games)
        {
            game.Keep();
        }
    }

    private GameViewer View(string game) => new(game, (before, after) => reader.Keep(reader.Note with { Text = reader.Note.Text.Replace(before, after, StringComparison.Ordinal) }));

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

    private PracticeOffer OfferPractice()
    {
        var offer = new PracticeOffer(reader.Workspace, this.ReadGames);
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
        this.Games.Select(viewer => viewer.Game).OfType<ChessGame>().Select(game => new NoteGame(reader.Note.Id, game)).Concat(this.NotesBeneath().SelectMany(ChessNotes.ReadGames));

    private IEnumerable<Note> NotesBeneath() =>
        reader.Workspace.Open.Web.Beneath(reader.Note.Id).Where(id => id != reader.Note.Id).Select(reader.Workspace.Open.Notebook.Find).OfType<Note>();
}
