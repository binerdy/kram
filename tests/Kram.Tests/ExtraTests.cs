using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.App.Remembering;
using Kram.App.Settings;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class ExtraTests : IDisposable
{
    private const string Position = "Where to?\n\n```fen\nrnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1\n```";

    private readonly string folder = Directory.CreateTempSubdirectory("kram-extra-").FullName;
    private readonly TestClock clock = new();
    private readonly FakeLlama llama = new();
    private readonly HttpClient http = new();

    private static IExtra Chess => BuiltInExtras.All.Single(extra => extra.Id == "chess");

    public void Dispose()
    {
        Texts.IsOnPhone = false;
        this.llama.Dispose();
        this.http.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Theory]
    [InlineData("en", 1280, 840)]
    [InlineData("de", 390, 780)]
    public Task Who_does_not_add_chess_never_sees_it(string language, int width, int height) => Run(() =>
    {
        Texts.Use(language);
        Texts.IsOnPhone = width < 640;
        using var workspace = this.Open();
        Begin(workspace);
        var window = Show(workspace, width, height);
        var page = Assert.IsType<NotesPage>(workspace.Navigator.Current);
        Assert.Empty(page.Extras);
        var note = Fill(workspace.Open.Notebook);
        workspace.ShowNote(note.Id);
        Assert.Empty(ReaderIn(workspace).Parts);
        Assert.Empty(ReaderIn(workspace).Missing);

        var settings = new SettingsPage(workspace);
        workspace.Navigator.Start(settings);
        window.Height = 1900;
        Save(window, $"extra-{language}-01-settings-off");
        ExtraRow Row() => settings.Extras.Single(row => row.Extra == Chess);
        Assert.DoesNotContain(settings.Extras, row => row.IsOn);
        settings.AddOrRemoveCommand.Execute(Row());
        Assert.True(Row().IsOn);
        Save(window, $"extra-{language}-02-settings-on");
        window.Height = height;

        workspace.ShowNotes();
        Assert.Same(Chess, Assert.Single(Assert.IsType<NotesPage>(workspace.Navigator.Current).Extras));
        Save(window, $"extra-{language}-03-notes-on");
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData("en", 1280, 840)]
    [InlineData("de", 390, 780)]
    public Task Without_chess_games_and_their_cards_wait_until_it_is_back(string language, int width, int height) => Run(() =>
    {
        Texts.Use(language);
        Texts.IsOnPhone = width < 640;
        using var workspace = this.Open();
        Begin(workspace);
        var window = Show(workspace, width, height);
        var open = workspace.Open;
        var game = ChessNotes.Import(open.Notebook, ChessTests.Opera, "Games").Start!;
        open.Cards.Add(game.Id, new CardDraft(Position, "e4"));
        open.Cards.Add(game.Id, new CardDraft("Who played it?", "Morphy"));
        open.Extras.Set(Chess, isOn: false);

        workspace.ShowNote(game.Id);
        var reader = ReaderIn(workspace);
        Save(window, $"extra-{language}-04-note-without");
        Assert.Empty(reader.Parts);
        Assert.DoesNotContain(reader.Blocks, block => block.Kind == App.Foundation.Markdown.BlockKind.Code);
        Assert.Single(reader.Cards.Cards);
        Assert.Equal("Who played it?", Assert.Single(open.Today).Question);

        reader.AddExtraCommand.Execute(Assert.Single(reader.Missing).Extra);
        Save(window, $"extra-{language}-05-note-with");
        Assert.Same(reader, ReaderIn(workspace));
        Assert.Empty(reader.Missing);
        Assert.Single(reader.Parts);
        Assert.Equal(2, reader.Cards.Cards.Count);
        Assert.Equal(2, open.Today.Count);
        Assert.NotNull(new StudyPage(workspace, [.. open.Cards.All.Where(card => card.Question == Position)]).Task);
        Assert.Equal(game.Text, open.Notebook.Find(game.Id)!.Text);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void Who_has_games_already_keeps_chess_and_a_choice_lasts()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        ExtraDesk Open(string device) => new(BuiltInExtras.All, disk.Folder(device), notebook.All);

        Assert.False(Open("new").IsOn(Chess));
        ChessNotes.Import(notebook, ChessTests.Opera, "Games");
        Assert.False(Open("new").IsOn(Chess));

        var known = Open("known");
        Assert.True(known.IsOn(Chess));
        known.Set(Chess, isOn: false);
        Assert.False(Open("known").IsOn(Chess));
    }

    [Fact]
    public void What_an_extra_writes_is_never_read_as_words() =>
        Assert.Empty(BuiltInExtras.All.SelectMany(extra => extra.Languages).Except(ExtraText.Languages));

    private Workspace Open() => new(new TestPlatform(this.folder, "kram-extra", Texts.IsOnPhone), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
}
