using System.IO.Compression;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.App.Opening;
using Kram.App.Overview;
using Kram.App.Remembering;
using Kram.App.Settings;
using Kram.App.Welcome;
using Kram.Core.Notes;
using Kram.Core.Opening;
using Kram.Core.Remembering;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

// Clicks through the real app without a screen. Pictures of every page land in .artifacts/screenshots.
[Collection(nameof(Stage))]
public sealed class AppTests : IDisposable
{
    private static readonly string Pipe = $"kram-test-{Guid.NewGuid():N}";

    private readonly string folder = Directory.CreateTempSubdirectory("kram-app").FullName;
    private readonly FakeLlama llama = new();
    private readonly TestClock clock = new();
    private readonly HttpClient http = new(new FakeGitHub());

    public void Dispose()
    {
        this.llama.Dispose();
        this.http.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Theory]
    [InlineData("en", true, 1280, 840)]
    [InlineData("de", false, 960, 640)]
    public Task Every_page_can_be_shown(string language, bool isDark, int width, int height) => Run(async () =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        using var workspace = this.CreateWorkspace();
        workspace.Start();
        var window = Show(workspace, width, height);
        void Picture(string name) => Save(window, $"{language}-{name}");

        Picture("01-welcome");
        Assert.IsType<WelcomePage>(workspace.Navigator.Current).BeginCommand.Execute(null);
        var recovery = Assert.IsType<RecoveryCodePage>(workspace.Navigator.Current);
        Picture("02-recovery");
        recovery.LastCharacters = recovery.Code[^4..];
        recovery.FinishCommand.Execute(null);
        Picture("03-connect");
        Assert.IsType<ConnectPage>(workspace.Navigator.Current).LaterCommand.Execute(null);
        Picture("04-notes-empty");

        var herring = Fill(workspace.Open.Notebook);
        workspace.ShowNote(herring.Id);
        var reader = ReaderIn(workspace);
        await reader.LookForCloseNotesTask;
        Picture("05-note");
        reader.SetUpModelCommand.Execute(null);
        Picture("05-settings-without-ai");
        await Assert.IsType<SettingsPage>(workspace.Navigator.Current).SetUpModelsCommand.ExecuteAsync(null);
        Assert.True(workspace.Models.CanWrite);
        workspace.ShowNote(herring.Id);
        reader = ReaderIn(workspace);
        await reader.LookForCloseNotesTask;

        reader.StartLinkingCommand.Execute(null);
        Picture("06-link");
        reader.StartLinkingCommand.Execute(null);

        this.llama.Answer = """{"links":[{"number":1,"relation":"Contradicts","reason":"One distracts, the other stays on the question"}]}""";
        await reader.SuggestLinksCommand.ExecuteAsync(null);
        this.llama.Answer = """{"thoughts":[{"name":"Smoked fish","passage":"strong-smelling smoked fish"}]}""";
        await reader.FindThoughtsCommand.ExecuteAsync(null);
        this.llama.Answer = """{"cards":[{"question":"What does a red herring do?","solution":"It distracts from the question."},{"question":"How do you spot one?","solution":"Ask whether it helps to answer the question."}]}""";
        await reader.Cards.DraftCommand.ExecuteAsync(null);
        Picture("07-suggestions");
        reader.Cards.KeepCommand.Execute(reader.Cards.Drafts[0]);
        reader.Cards.KeepCommand.Execute(reader.Cards.Drafts[0]);
        Picture("08-cards-of-a-note");

        reader.EditCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var text = window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "TextArea");
        text.Focus();
        text.CaretIndex = text.Text!.Length;
        window.KeyTextInput(" See @arg");
        Picture("09-write");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Contains("See [Argument](argument-", text.Text, StringComparison.Ordinal);

        window.KeyTextInput(" #ex");
        Picture("09-write-tag");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.EndsWith(" #exam ", text.Text, StringComparison.Ordinal);

        var count = workspace.Open.Notebook.All.Count;
        window.KeyTextInput(" @Nobody");
        Assert.True(((NoteEditor)((NotesPage)workspace.Navigator.Current).Pane!).Picker.IsOpen);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.EndsWith($" @Nobody{Environment.NewLine}", text.Text, StringComparison.Ordinal);
        Assert.Equal(count, workspace.Open.Notebook.All.Count);

        window.KeyTextInput("@arg");
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        window.KeyTextInput("u");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.EndsWith($"{Environment.NewLine}@argu{Environment.NewLine}", text.Text, StringComparison.Ordinal);

        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.False(((NoteEditor)((NotesPage)workspace.Navigator.Current).Pane!).Picker.IsOpen);

        workspace.Navigator.Start(new OverviewPage(workspace));
        Picture("10-fields");
        workspace.Navigator.Start(new CardsPage(workspace));
        Picture("11-cards");
        ((CardsPage)workspace.Navigator.Current).BeginCommand.Execute(null);
        var study = Assert.IsType<StudyPage>(workspace.Navigator.Current);
        Dispatcher.UIThread.RunJobs();
        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        Assert.True(study.CanAnswer);
        Picture("12-study");
        study.AnswerCommand.Execute(Answer.NotKnown);
        study.TurnCommand.Execute(null);
        study.AnswerCommand.Execute(Answer.Good);
        study.TurnCommand.Execute(null);
        study.AnswerCommand.Execute(Answer.Good);
        Picture("13-study-done");
        Assert.True(study.IsDone);

        workspace.Navigator.Start(new SettingsPage(workspace));
        Picture("14-settings");
        workspace.ShowNote(herring.Id);
        var deleting = ReaderIn(workspace).DeleteCommand.ExecuteAsync(null);
        Picture("15-delete");
        workspace.Dialogs.Current!.No();
        await deleting;

        workspace.Navigator.Start(new SettingsPage(workspace));
        Connect(workspace);
        await RenewAsync(workspace, FakeHinkelstein.Secret);
        Assert.IsType<RecoveryCodePage>(workspace.Navigator.Current);
        Picture("17-new-recovery-code");
        workspace.Navigator.Back();
        Picture("18-settings-connected");

        window.Close();
        using var closed = this.CreateWorkspace();
        closed.Start();
        var again = Show(closed, width, height);
        Save(again, $"{language}-16-closed");
        Assert.IsType<ClosedPage>(closed.Navigator.Current).AskForCodeCommand.Execute(null);
        Save(again, $"{language}-19-closed-code");
        again.Close();
    });

    [Theory]
    [InlineData("en", true)]
    [InlineData("de", false)]
    public Task Every_page_fits_a_phone(string language, bool isDark) => Run(async () =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        using var workspace = this.CreateWorkspace(isPhone: true);
        workspace.Start();
        var window = Show(workspace, 390, 780);
        void Picture(string name) => Save(window, $"phone-{language}-{name}");

        Picture("01-welcome");
        ((WelcomePage)workspace.Navigator.Current!).BeginCommand.Execute(null);
        var recovery = (RecoveryCodePage)workspace.Navigator.Current;
        Picture("02-recovery");
        recovery.LastCharacters = recovery.Code[^4..];
        recovery.FinishCommand.Execute(null);
        Picture("03-connect");
        ((ConnectPage)workspace.Navigator.Current).LaterCommand.Execute(null);

        var herring = Fill(workspace.Open.Notebook);
        workspace.ShowNotes();
        Picture("04-notes");
        var page = (NotesPage)workspace.Navigator.Current;
        Assert.True(page.ShowsList);
        Assert.False(page.ShowsPane);
        page.Show(herring.Id);
        await ReaderIn(workspace).LookForCloseNotesTask;
        Picture("05-note");
        Assert.False(page.ShowsList);
        ReaderIn(workspace).Cards.WriteCommand.Execute(null);
        ReaderIn(workspace).Cards.Drafts[0].Question = "What does a red herring do?";
        ReaderIn(workspace).Cards.Drafts[0].Solution = "It distracts from the question.";
        ReaderIn(workspace).Cards.KeepCommand.Execute(ReaderIn(workspace).Cards.Drafts[0]);
        ReaderIn(workspace).StartLinkingCommand.Execute(null);
        Picture("06-link");
        page.ListTag("exam");
        Assert.True(page.ShowsList);
        Picture("06-tag");
        Assert.True(page.GoBack());
        Assert.Equal(herring.Id, ReaderIn(workspace).Note.Id);
        page.Edit(herring);
        Picture("07-write");
        page.Edit(new Note { Name = "Syllogism", Text = $"Source: {LinkMarkdown.Print("Introduction to Logic", workspace.Open.Notebook.All.Single(note => note.Name == "Introduction to Logic").Id)}, chapter 5\n\nTwo claims from which a third one follows." });
        Picture("08-write-source");

        workspace.Navigator.Start(new OverviewPage(workspace));
        Picture("09-overview");
        workspace.Navigator.Start(new CardsPage(workspace));
        Picture("10-cards");
        ((CardsPage)workspace.Navigator.Current).BeginCommand.Execute(null);
        ((StudyPage)workspace.Navigator.Current).TurnCommand.Execute(null);
        Picture("11-study");
        workspace.Navigator.Start(new SettingsPage(workspace));
        Connect(workspace);
        Picture("12-settings");
        window.Close();

        using var closed = this.CreateWorkspace(isPhone: true);
        closed.Start();
        window = Show(closed, 390, 780);
        ((ClosedPage)closed.Navigator.Current!).AskForCodeCommand.Execute(null);
        Picture("13-closed");
        window.Close();
    });

    [Fact]
    public Task The_back_button_of_a_phone_goes_step_by_step() => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace(isPhone: true);
        Begin(workspace);
        var herring = Fill(workspace.Open.Notebook);
        var argument = workspace.Open.Notebook.All.Single(note => note.Name == "Argument");
        var page = Assert.IsType<NotesPage>(workspace.Navigator.Current);
        page.IsNarrow = true;
        page.Show(herring.Id);
        page.Show(argument.Id);
        page.Edit(argument);
        ((NoteEditor)page.Pane!).Text = "Reasons for a claim.";

        Assert.True(workspace.GoBack());
        Assert.Equal("Reasons for a claim.", ReaderIn(workspace).Note.Text);
        var deleting = ReaderIn(workspace).DeleteCommand.ExecuteAsync(null);
        Assert.True(workspace.GoBack());
        await deleting;
        Assert.NotNull(workspace.Open.Notebook.Find(argument.Id));
        Assert.True(workspace.GoBack());
        Assert.Equal(herring.Id, ReaderIn(workspace).Note.Id);
        Assert.True(workspace.GoBack());
        Assert.True(page.ShowsList);
        Assert.False(workspace.GoBack());
    });

    [Fact]
    public Task A_phone_exports_everything_as_one_file() => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace(isPhone: true);
        Begin(workspace);
        var herring = Fill(workspace.Open.Notebook);
        workspace.Open.Cards.Add(herring.Id, new CardDraft("q", "a"));

        var exporting = new SettingsPage(workspace).ExportCommand.ExecuteAsync(null);
        workspace.Dialogs.Current!.Yes();
        await exporting;

        await using var zip = await ZipFile.OpenReadAsync(Assert.Single(Directory.GetFiles(Path.Combine(this.folder, "chosen"), "*.zip")), TestContext.Current.CancellationToken);
        Assert.Equal(workspace.Open.Notebook.All.Count + 1, zip.Entries.Count(entry => !entry.FullName.Contains('/', StringComparison.Ordinal)));
        Assert.NotNull(zip.GetEntry("index.md"));
        Assert.Single(zip.Entries, entry => entry.FullName.StartsWith("flashcards/", StringComparison.Ordinal));
        Assert.NotNull(zip.GetEntry($"{herring.Id}.md"));
    });

    [Fact]
    public Task Notes_written_before_closing_are_there_after_opening_with_the_code() => Run(async () =>
    {
        Texts.Use("en");
        string code;
        using (var workspace = this.CreateWorkspace())
        {
            code = Begin(workspace);
            var page = Assert.IsType<NotesPage>(workspace.Navigator.Current);
            page.NewThoughtCommand.Execute(null);
            var editor = Assert.IsType<NoteEditor>(page.Pane);
            editor.Name = "Menhir";
            editor.Text = "A standing stone.";
        }

        using var reopened = this.CreateWorkspace();
        reopened.Start();
        var closed = Assert.IsType<ClosedPage>(reopened.Navigator.Current);
        closed.Code = "wrong";
        await closed.UseCodeCommand.ExecuteAsync(null);
        Assert.False(reopened.IsOpen);
        Assert.True(reopened.Activity.HasNotice);
        closed.Code = code;
        await closed.UseCodeCommand.ExecuteAsync(null);

        Assert.Equal("A standing stone.", Assert.Single(reopened.Open.Notebook.All).Text);
    });

    [Fact]
    public Task A_new_recovery_code_counts_only_once_it_is_written_down() => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        var former = Begin(workspace);
        workspace.Navigator.Start(new SettingsPage(workspace));
        Connect(workspace);

        await RenewAsync(workspace, FakeHinkelstein.Secret);
        var cancelled = Assert.IsType<RecoveryCodePage>(workspace.Navigator.Current);
        cancelled.CancelCommand.Execute(null);
        Assert.IsType<SettingsPage>(workspace.Navigator.Current);
        Assert.True(this.Opens(former));
        Assert.False(this.Opens(cancelled.Code));

        await RenewAsync(workspace, FakeHinkelstein.Secret);
        var page = Assert.IsType<RecoveryCodePage>(workspace.Navigator.Current);
        page.LastCharacters = "????";
        await page.FinishCommand.ExecuteAsync(null);
        Assert.True(this.Opens(former));
        page.LastCharacters = page.Code[^4..];
        await page.FinishCommand.ExecuteAsync(null);

        Assert.IsType<SettingsPage>(workspace.Navigator.Current);
        Assert.True(this.Opens(page.Code));
        Assert.False(this.Opens(former));
    });

    [Theory]
    [InlineData(FakeHinkelstein.Refusal)]
    [InlineData(FakeHinkelstein.OtherSecret)]
    public Task Without_the_right_touch_there_is_no_new_recovery_code(string reply) => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        var former = Begin(workspace);
        workspace.Navigator.Start(new SettingsPage(workspace));
        Connect(workspace);

        await RenewAsync(workspace, reply);

        Assert.IsType<SettingsPage>(workspace.Navigator.Current);
        Assert.True(this.Opens(former));
    });

    [Fact]
    public Task Renaming_while_writing_keeps_one_former_name_and_every_link() => Run(() =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        Begin(workspace);
        var logic = workspace.Open.Notebook.Save(new Note { Name = "Logic" });
        var fallacies = workspace.Open.Notebook.Save(new Note { Name = "Formal fallacies", Links = [new Link(LinkKind.PartOf, logic.Id, "Logic")] });
        var page = new NotesPage(workspace);
        workspace.Navigator.Start(page);

        page.Edit(fallacies);
        var editor = (NoteEditor)page.Pane!;
        editor.Name = "Err";
        editor.Save();
        editor.Name = "Errors of form";
        editor.FinishCommand.Execute(null);

        var note = workspace.Open.Notebook.Find(fallacies.Id)!;
        Assert.Equal(["Formal fallacies"], note.FormerNames);
        Assert.Equal(logic.Id, Assert.Single(note.Links).To);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Linking_joining_and_deleting_from_the_note_itself() => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        Begin(workspace);
        var herring = Fill(workspace.Open.Notebook);
        var notebook = workspace.Open.Notebook;
        var argument = notebook.All.Single(note => note.Name == "Argument");
        workspace.ShowNote(argument.Id);
        var reader = ReaderIn(workspace);

        reader.LinkTo(herring, LinkKind.BuildsOn, string.Empty);
        Assert.Empty(notebook.Find(argument.Id)!.Links);
        reader.UnlinkCommand.Execute(reader.Map.Above.SelectMany(group => group.Members).Single(neighbour => neighbour.Note.Id == herring.Id));
        Assert.DoesNotContain(notebook.Find(herring.Id)!.Links, link => link.To == argument.Id);
        reader.LinkTo(notebook.Find(herring.Id)!, LinkKind.BuildsOn, "now it can");
        Assert.Equal("now it can", Assert.Single(notebook.Find(argument.Id)!.Links).Reason);

        var card = workspace.Open.Cards.Add(argument.Id, new CardDraft("q", "a"));
        var joining = NoteJoin.AskAsync(reader.Page, notebook.Find(argument.Id)!, notebook.Find(herring.Id)!);
        workspace.Dialogs.Current!.Yes();
        await joining;
        Assert.Null(notebook.Find(argument.Id));
        Assert.Equal(herring.Id, workspace.Open.Cards.All.Single(known => known.Id == card.Id).NoteId);

        workspace.ShowNote(herring.Id);
        var deleting = ReaderIn(workspace).DeleteCommand.ExecuteAsync(null);
        workspace.Dialogs.Current.Yes();
        await deleting;
        Assert.Null(notebook.Find(herring.Id));
        Assert.Empty(workspace.Open.Cards.All);
    });

    [Fact]
    public Task Type_and_tag_narrow_the_list_and_a_new_note_fits_in() => Run(() =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        Begin(workspace);
        var page = Assert.IsType<NotesPage>(workspace.Navigator.Current);
        Assert.False(page.HasFilters);
        var herring = Fill(workspace.Open.Notebook);
        workspace.ShowNote(herring.Id);
        page = (NotesPage)workspace.Navigator.Current;
        var window = Show(workspace, 1280, 840);
        Assert.Equal(["All tags", "#debate", "#exam"], page.Tags.Select(tag => tag.Name));

        page.ListTag("Exam");
        Assert.Equal(["Introduction to Logic", "Red herring"], page.Items.Select(item => item.Name).Order());
        Save(window, "en-20-filtered");
        page.Kind = page.Kinds.Single(kind => kind.Value == NoteKind.Source);
        Assert.Equal(["Introduction to Logic"], page.Items.Select(item => item.Name));

        page.NewThoughtCommand.Execute(null);
        var editor = Assert.IsType<NoteEditor>(page.Pane);
        editor.Save();
        Assert.Empty(editor.Id);
        editor.Name = "Being and Time";
        editor.Author = "Heidegger";
        editor.FinishCommand.Execute(null);
        Assert.Equal(["Being and Time", "Introduction to Logic"], page.Items.Select(item => item.Name).Order());

        page.Kind = page.Kinds.Single(kind => kind.Value == NoteKind.Principle);
        foreach (var note in workspace.Open.Notebook.All.ToList())
        {
            workspace.Open.Notebook.Save(note with { Kind = NoteKind.Thought, Text = note.Text.Replace("#exam", string.Empty, StringComparison.Ordinal) });
        }

        page.Refresh();
        Assert.Empty(page.Items);
        Assert.True(page.HasFilters);

        page.ListTag("debate");
        workspace.Open.Notebook.Save(herring with { Text = "Nothing." });
        page.Refresh();
        Assert.Equal("All tags", page.Tag?.Name);
        Assert.Equal(workspace.Open.Notebook.All.Count, page.Items.Count);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task Exported_notes_are_readable_and_link_to_each_other() => Run(async () =>
    {
        Texts.Use("en");
        using var workspace = this.CreateWorkspace();
        Begin(workspace);
        var herring = Fill(workspace.Open.Notebook);
        var settings = new SettingsPage(workspace);

        var exporting = settings.ExportCommand.ExecuteAsync(null);
        workspace.Dialogs.Current!.Yes();
        await exporting;

        var files = Directory.GetFiles(Path.Combine(this.folder, "chosen"), "*.md", SearchOption.AllDirectories);
        Assert.Equal(workspace.Open.Notebook.All.Count, files.Count(file => workspace.Open.Notebook.Find(Path.GetFileNameWithoutExtension(file)) is not null));
        var text = await File.ReadAllTextAsync(files.Single(file => Path.GetFileNameWithoutExtension(file) == herring.Id));
        Assert.All(herring.Links, link => Assert.Contains($"({link.To}.md)", text, StringComparison.Ordinal));
    });

    private static void Connect(Workspace workspace) => workspace.Door.Add(new PasskeySecret("cGFzcw", "secret"u8.ToArray()), workspace.Open.Key);

    private static async Task RenewAsync(Workspace workspace, string reply)
    {
        var asked = FakeHinkelstein.AnswerOnceAsync(Pipe, reply);
        await Assert.IsType<SettingsPage>(workspace.Navigator.Current).RenewCodeCommand.ExecuteAsync(null);
        await asked;
    }

    private bool Opens(string code)
    {
        try
        {
            new Door(Path.Combine(this.folder, "door.json")).Open(RecoveryCode.Read(code)!).Dispose();
            return true;
        }
        catch (OpeningException)
        {
            return false;
        }
    }

    private Workspace CreateWorkspace(bool isPhone = false)
    {
        Texts.IsOnPhone = isPhone;
        return new(new TestPlatform(this.folder, Pipe, isPhone), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
    }
}
