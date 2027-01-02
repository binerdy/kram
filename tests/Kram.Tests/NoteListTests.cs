using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Notes;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class NoteListTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-list").FullName;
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
    [InlineData(false)]
    [InlineData(true)]
    public Task Topics_come_first_and_hold_what_is_part_of_them(bool isPhone) => Run(() =>
    {
        using var workspace = this.Open(isPhone);
        this.Write(workspace, "Loose and old");
        this.Write(workspace, "Chess");
        this.Write(workspace, "Openings", "Chess");
        this.Write(workspace, "Philidor for Black", "Openings");
        this.Write(workspace, "Endgames", "Chess");
        this.Write(workspace, "Logic");
        this.Write(workspace, "Formal Logic", "Logic");
        this.Write(workspace, "Loose and new");
        workspace.ShowNotes();
        var page = (NotesPage)workspace.Navigator.Current!;

        Assert.Equal(["Chess", ". Openings", ". . Philidor for Black", ". Endgames", "Logic", ". Formal Logic", "Loose and new", "Loose and old"], Lines(page));
        Assert.Equal([3, 1, 0, 0, 1, 0, 0, 0], page.Items.Select(row => row.Beneath));
        var window = isPhone ? Show(workspace, 390, 780) : Show(workspace, 1280, 840);
        Save(window, $"{(isPhone ? "phone-" : string.Empty)}en-60-topics");

        page.FoldCommand.Execute(Row(page, "Openings"));
        page.FoldCommand.Execute(Row(page, "Chess"));
        Assert.Equal(["Chess", "Logic", ". Formal Logic", "Loose and new", "Loose and old"], Lines(page));
        Save(window, $"{(isPhone ? "phone-" : string.Empty)}en-61-topics-folded");
        page.Refresh();
        Assert.Equal("Logic", Lines(page)[1]);

        page.FoldCommand.Execute(Row(page, "Chess"));
        Assert.Equal(["Chess", ". Openings", ". Endgames", "Logic", ". Formal Logic", "Loose and new", "Loose and old"], Lines(page));

        page.Search = "o";
        Assert.All(page.Items, row => Assert.False(row.IsTopic));
        Assert.Contains("Philidor for Black", Lines(page));
        page.Search = string.Empty;
        Assert.Equal(7, page.Items.Count);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task A_note_in_two_topics_stays_chosen_where_it_was_tapped() => Run(() =>
    {
        using var workspace = this.Open();
        this.Write(workspace, "Art");
        this.Write(workspace, "Maths");
        this.Write(workspace, "Symmetry", "Art", "Maths");
        workspace.ShowNotes();
        var page = (NotesPage)workspace.Navigator.Current!;
        Assert.Equal(["Art", ". Symmetry", "Maths", ". Symmetry"], Lines(page));

        page.Selected = page.Items[3];

        Assert.Equal(3, page.Items.IndexOf(page.Selected));
        Assert.Equal("Symmetry", ReaderIn(workspace).Note.Name);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Notes_in_a_circle_do_not_vanish() => Run(() =>
    {
        using var workspace = this.Open();
        var hen = this.Write(workspace, "Hen");
        var egg = this.Write(workspace, "Egg", "Hen");
        workspace.Open.Notebook.Save(hen with { Links = [new Link(LinkKind.PartOf, egg.Id, "Egg")] });
        workspace.ShowNotes();

        Assert.Equal(["Egg", "Hen"], Lines((NotesPage)workspace.Navigator.Current!).Order());
        return Task.CompletedTask;
    });

    [Fact]
    public Task Folding_far_below_the_open_note_does_not_move_the_list() => Run(() =>
    {
        using var workspace = this.Open();
        for (var number = 10; number < 60; number++)
        {
            this.Write(workspace, $"Topic {number}");
            this.Write(workspace, $"Part {number}", $"Topic {number}");
        }

        workspace.ShowNotes();
        var page = (NotesPage)workspace.Navigator.Current!;
        page.Selected = page.Items[0];
        var window = Show(workspace, 1280, 840);
        Dispatcher.UIThread.RunJobs();
        var list = window.GetVisualDescendants().OfType<ListBox>().Single(box => box.Name == "NoteList");
        list.ScrollIntoView(70);
        Dispatcher.UIThread.RunJobs();
        var before = list.Scroll!.Offset.Y;
        Assert.True(before > 0);

        page.FoldCommand.Execute(page.Items[68]);
        Dispatcher.UIThread.RunJobs();

        Assert.InRange(list.Scroll.Offset.Y, before - 60, before + 60);
        Assert.Same(page.Items[0], page.Selected);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void What_is_folded_is_remembered_but_cannot_be_read_on_the_disk()
    {
        using var disk = new TestDisk();
        new FoldedTopics(disk.Folder("folded")).Set("chess-abc", isFolded: true);

        Assert.DoesNotContain("chess", File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(disk.Path, "folded")))), StringComparison.Ordinal);
        var reopened = new FoldedTopics(disk.Folder("folded"));
        Assert.True(reopened.Has("chess-abc"));
        reopened.Set("chess-abc", isFolded: false);
        Assert.False(new FoldedTopics(disk.Folder("folded")).Has("chess-abc"));
    }

    private static List<string> Lines(NotesPage page) => [.. page.Items.Select(row => string.Concat(Enumerable.Repeat(". ", row.Depth)) + row.Name)];

    private static NoteRow Row(NotesPage page, string name) => page.Items.Single(row => row.Name == name);

    private Workspace Open(bool isPhone = false)
    {
        Texts.Use("en");
        Texts.IsOnPhone = isPhone;
        var workspace = new Workspace(new TestPlatform(this.folder, "kram-list", isPhone), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        return workspace;
    }

    private Note Write(Workspace workspace, string name, params string[] topics)
    {
        this.clock.Pass(TimeSpan.FromMinutes(1));
        var notebook = workspace.Open.Notebook;
        return notebook.Save(new Note { Name = name, Links = [.. topics.Select(topic => new Link(LinkKind.PartOf, notebook.All.Single(note => note.Name == topic).Id, topic))] });
    }
}
