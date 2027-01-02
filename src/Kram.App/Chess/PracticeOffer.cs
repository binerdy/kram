using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Chess;
using Kram.Core.Notes;

namespace Kram.App.Chess;

// Lets the person practise all games of a note and of everything beneath it together.
public sealed partial class PracticeOffer(Workspace workspace, Func<IEnumerable<NoteGame>> read) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBlack))]
    public partial bool IsWhite { get; set; } = read().FirstOrDefault()?.Game.IsForWhite ?? true;

    public bool IsBlack
    {
        get => !this.IsWhite;
        set => this.IsWhite = !value;
    }

    [RelayCommand]
    private void Practise(PracticeWay way)
    {
        var games = read().ToList();
        if (!new Theory([.. games.Select(game => game.Game)], this.IsWhite).Questions.Any())
        {
            workspace.Activity.Tell(Texts.Get("chess.nothingToAsk"));
            return;
        }

        workspace.Navigator.Go(new QuizPage(workspace, games, this.IsWhite, way));
    }
}
