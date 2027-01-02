using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Chess;
using Kram.Core.Notes;

namespace Kram.App.Chess;

// Turns chess games from a file or from a pasted text into notes.
public sealed partial class ImportPage(Workspace workspace) : Page
{
    private const int ManyGames = 50;

    public override string Title => Texts.Get("chess.import");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPasted))]
    public partial string Pasted { get; set; } = string.Empty;

    public bool HasPasted => this.Pasted.Trim().Length > 0;

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        if (await workspace.Folders.OpenFileAsync(Texts.Get("chess.file")) is { } file)
        {
            await this.ImportAsync(file.Text, Path.GetFileNameWithoutExtension(file.Name));
        }
    }

    [RelayCommand]
    private Task ImportPastedAsync() => this.ImportAsync(this.Pasted, Texts.Get("chess.topic"));

    [RelayCommand]
    private void Cancel() => workspace.Navigator.Back();

    private async Task ImportAsync(string text, string topic)
    {
        var count = Pgn.Split(text).Count();
        if (count == 0)
        {
            workspace.Activity.Warn(Texts.Get("chess.none"));
            return;
        }

        var question = new Question { Title = Texts.Format("chess.manyTitle", count), Message = Texts.Get("chess.manyHelp"), Accept = Texts.Get("chess.importDo") };
        if (count > ManyGames && !await workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            return;
        }

        this.Tell(ChessNotes.Import(workspace.Open.Notebook, text, topic));
    }

    private void Tell(ChessImport result)
    {
        if (result.Start is { } start)
        {
            workspace.ShowNote(start.Id);
        }

        var known = result.Doubles > 0 ? Texts.Format("chess.doubles", result.Doubles) : string.Empty;
        var news = $"{Texts.Format("chess.imported", result.Added)} {known}".Trim();
        if (result.Problems.Count > 0)
        {
            workspace.Activity.Warn($"{news} {Texts.Format("chess.unreadable", result.Problems.Count, result.Problems[0])}");
        }
        else
        {
            workspace.Activity.Tell(news);
        }
    }
}
