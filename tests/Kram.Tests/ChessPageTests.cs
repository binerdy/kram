using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Kram.App.Chess;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.App.Remembering;
using Kram.Core.Chess;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class ChessPageTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-chess-").FullName;
    private readonly TestClock clock = new();
    private readonly FakeLlama llama = new();
    private readonly HttpClient http = new();

    public void Dispose()
    {
        this.llama.Dispose();
        this.http.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Theory]
    [InlineData("en", true, 1280, 840)]
    [InlineData("de", false, 390, 780)]
    public Task A_game_from_a_file_can_be_read_and_asked_for(string language, bool isDark, int width, int height) => Run(async () =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        var chosen = new ChosenFolder(Path.Combine(this.folder, "chosen")) { File = new PickedFile("Opera.pgn", ChessTests.Opera) };
        Texts.IsOnPhone = width < 640;
        using var workspace = new Workspace(new TestPlatform(this.folder, "kram-chess", Texts.IsOnPhone), chosen, this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        workspace.Open.Extras.Set(BuiltInExtras.All[0], isOn: true);
        workspace.ShowNotes();
        var window = Show(workspace, width, height);
        void Picture(string name) => Save(window, $"chess-{language}-{name}");

        ((NotesPage)workspace.Navigator.Current!).StartExtraCommand.Execute(BuiltInExtras.All[0]);
        Picture("01-import");
        await Assert.IsType<ImportPage>(workspace.Navigator.Current).OpenFileCommand.ExecuteAsync(null);
        var game = Assert.Single(GamesIn(workspace).Games);
        for (var move = 0; move < 6; move++)
        {
            game.NextCommand.Execute(null);
        }

        Assert.Equal("3... Bg4", game.Label);
        Picture("02-game");
        workspace.Activity.CloseNotice();
        window.Height = 1500;
        Picture("02-game-whole");
        window.Height = height;
        game.WriteCommand.Execute(null);
        Assert.StartsWith("The bishop", game.Draft, StringComparison.Ordinal);
        game.BackCommand.Execute(null);
        game.WriteCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        window.KeyTextInput("White opens the centre");
        window.Height = 1500;
        Picture("02-writing");
        window.Height = height;
        game.NextCommand.Execute(null);
        Assert.Equal("3... Bg4", game.Label);
        Assert.Same(game, Assert.Single(GamesIn(workspace).Games));
        game.BackCommand.Execute(null);
        Assert.Equal(("3. d4", "White opens the centre"), (game.Label, game.Comment));
        Assert.Contains("3. d4 {White opens the centre} Bg4 {The bishop", workspace.Open.Notebook.All.Single().Text, StringComparison.Ordinal);
        var practice = GamesIn(workspace).Practice!;
        Assert.True(practice.IsWhite);
        practice.IsBlack = true;
        Assert.True(game.IsFlipped);
        practice.IsWhite = true;
        practice.PractiseCommand.Execute(PracticeWay.WholeLine);
        var line = Assert.IsType<QuizPage>(workspace.Navigator.Current);
        Picture("03-line");

        Play(window, "e2", "e4");
        Assert.Equal(new Square(4, 3), line.LastMove?.To);
        line.ContinueCommand.Execute(null);
        Play(window, "b1", "c3");
        Assert.True(line.IsAsking);
        Assert.Contains("Nc3", line.Message, StringComparison.Ordinal);
        line.GiveHintCommand.Execute(null);
        Picture("04-wrong");
        Play(window, "g1", "f3");
        Assert.True(line.CanContinue);
        line.ContinueCommand.Execute(null);
        Play(window, "d2", "d4");
        Assert.Equal("White opens the centre", line.Comment);
        Picture("05-comment");
        line.ContinueCommand.Execute(null);
        PlayToTheEnd(workspace, line);
        Picture("06-line-done");
        Assert.Contains("2. Nf3", line.Missed, StringComparison.Ordinal);
        var card = Assert.Single(workspace.Open.Cards.All);
        Assert.Equal("2. Nf3", card.Solution);
        line.BeginCommand.Execute(null);
        Assert.True(line.IsAsking);
        line.StopCommand.Execute(null);

        GamesIn(workspace).Practice!.PractiseCommand.Execute(PracticeWay.OneMove);
        var single = Assert.IsType<QuizPage>(workspace.Navigator.Current);
        single.GiveAnswerCommand.Execute(null);
        single.ContinueCommand.Execute(null);
        Picture("07-one-move");
        PlayToTheEnd(workspace, single);
        Assert.Contains("10", single.Result, StringComparison.Ordinal);
        Picture("08-positions-done");
        single.StopCommand.Execute(null);

        workspace.Navigator.Go(new StudyPage(workspace, [card]));
        var study = (StudyPage)workspace.Navigator.Current;
        Picture("09-card");
        Play(window, "b1", "c3");
        Assert.False(study.CanAnswer);
        Picture("10-card-wrong");
        study.GoOnCommand.Execute(null);
        Assert.False(study.IsDone);
        Play(window, "g1", "f3");
        Assert.Contains("Nf3", Assert.IsType<BoardTask>(study.Task).Verdict, StringComparison.Ordinal);
        Picture("11-card-right");
        study.GoOnCommand.Execute(null);
        Assert.True(study.IsDone);
        Assert.True(new MoveMemory(workspace.Open.Answers, this.clock).IsKnown(Pgn.Read("1. e4 e5").Points.Last().Position));
        window.Close();
        Texts.IsOnPhone = false;
    });

    [Fact]
    public Task A_topic_practises_all_games_beneath_it() => Run(() =>
    {
        Texts.Use("en");
        using var workspace = new Workspace(new TestPlatform(this.folder, "kram-chess"), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        workspace.Open.Extras.Set(BuiltInExtras.All[0], isOn: true);
        var window = Show(workspace, 1280, 840);
        var topic = ChessNotes.Import(workspace.Open.Notebook, "1. d4 d5 2. Nc3 Nf6 *\n\n1. d4 d5 2. Nc3 c6 3. Bf4 *\n\n1. d4 Nf6 2. Nc3 *", "Openings").Start!;
        workspace.ShowNote(topic.Id);
        Save(window, "chess-topic");

        GamesIn(workspace).Practice!.PractiseCommand.Execute(PracticeWay.OneMove);

        var page = Assert.IsType<QuizPage>(workspace.Navigator.Current);
        page.GiveAnswerCommand.Execute(null);
        page.ContinueCommand.Execute(null);
        PlayToTheEnd(workspace, page);
        Assert.Contains("4", page.Known, StringComparison.Ordinal);
        Assert.NotEqual(topic.Id, Assert.Single(workspace.Open.Cards.All).NoteId);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task Of_a_large_game_only_the_line_one_is_in_is_written_out() => Run(() =>
    {
        var long1 = string.Concat(Enumerable.Range(0, 60).Select(round => $"{(4 * round) + 2}. Nc3 Nc6 {(4 * round) + 3}. Nb1 Nb8 {(4 * round) + 4}. Nf3 Nf6 {(4 * round) + 5}. Ng1 Ng8 "));
        var viewer = new GameViewer($"1. e4 e5 (1... c5 2. Nf3 (2. c3 d5) 2... d6) (1... a6) {long1}", (_, _) => { });
        string Written() => string.Concat(viewer.Moves[0].Pieces.Select(piece => piece.Text));

        Assert.StartsWith("1. e4 e5 (1... c5 …) (1... a6) 2. Nc3 Nc6", Written(), StringComparison.Ordinal);
        viewer.Jump("2");
        Assert.Equal("1... c5", viewer.Label);
        Assert.Equal("1. e4 c5 (1... e5 …) (1... a6) 2. Nf3 (2. c3 …) 2... d6 ", Written());
        return Task.CompletedTask;
    });

    private static NoteGames GamesIn(Workspace workspace) => Assert.IsType<NoteGames>(Assert.Single(ReaderIn(workspace).Parts));

    private static void PlayToTheEnd(Workspace workspace, QuizPage page)
    {
        var theory = new Core.Chess.Theory([.. workspace.Open.Notebook.All.SelectMany(ChessNotes.ReadGames).Select(game => game.Game)], isWhite: true);
        while (!page.IsDone)
        {
            page.PlayCommand.Execute(theory.Ask(page.Shown)!.Wanted.Move!.Value);
            page.ContinueCommand.Execute(null);
        }
    }

    private static void Play(Window window, string from, string to)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        var board = window.GetVisualDescendants().OfType<ChessBoard>().Single(shown => shown.IsEffectivelyVisible);
        Point On(string square) => board.TranslatePoint(board.CenterOf(Square.Read(square)), window)!.Value;
        window.MouseDown(On(from), MouseButton.Left);
        window.MouseUp(On(from), MouseButton.Left);
        window.MouseDown(On(to), MouseButton.Left);
        window.MouseUp(On(to), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
