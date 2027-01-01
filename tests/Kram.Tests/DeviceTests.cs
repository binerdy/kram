using Avalonia;
using Avalonia.Styling;
using Kram.App.Devices;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

// Two whole apps next to each other, linked and synced only through their pages.
[Collection(nameof(Stage))]
public sealed class DeviceTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly string folder = Directory.CreateTempSubdirectory("kram-devices").FullName;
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
    [InlineData("en", true)]
    [InlineData("de", false)]
    public Task Linking_then_deciding_about_a_note_that_both_changed(string language, bool isDark) => Run(async () =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        using var desk = this.Create("Desk", out _);
        using var phone = this.Create("Pixel 9", out var camera, isPhone: true);
        Begin(desk);
        Begin(phone);
        var window = Show(desk, 1280, 840);
        var screen = Show(phone, 390, 780);
        var herring = Fill(desk.Open.Notebook);
        desk.Open.Cards.Add(herring.Id, new CardDraft("q", "a"));
        var own = phone.Open.Notebook.Save(new Note { Name = "Written on the way" });

        phone.Navigator.Start(new DevicesPage(phone));
        Save(screen, $"phone-{language}-20-devices");
        desk.Navigator.Start(new DevicesPage(desk));
        Save(window, $"{language}-20-devices");
        ((DevicesPage)desk.Navigator.Current!).ShowCodeCommand.Execute(null);
        var linking = Assert.IsType<LinkPage>(desk.Navigator.Current);
        await Until(() => linking.ShowsCode);
        Save(window, $"{language}-21-link");
        camera.Code = TestDevice.Nearby(linking.Code);
        var scanning = ((DevicesPage)phone.Navigator.Current!).ScanCodeCommand.ExecuteAsync(null);
        await Until(() => desk.Dialogs.Current is not null);
        Save(window, $"{language}-22-link-question");
        desk.Dialogs.Current!.Yes();
        await scanning;
        await Until(() => linking.IsLinked);
        Save(window, $"{language}-23-linked");
        Save(screen, $"phone-{language}-21-linked");

        Assert.Equal(desk.Open.Notebook.All.Select(note => note.Id).Order(), phone.Open.Notebook.All.Select(note => note.Id).Order());
        Assert.NotNull(desk.Open.Notebook.Find(own.Id));
        Assert.Single(phone.Open.Cards.All);

        var argument = desk.Open.Notebook.All.Single(note => note.Name == "Argument");
        this.Rewrite(desk, argument.Id, "Reasons that support a claim. It can still be wrong.");
        this.Rewrite(phone, argument.Id, "Reasons that carry a claim. It can still be wrong.");
        this.Rewrite(desk, argument.Id, "Reasons that speak for a claim. It can still be wrong.");
        linking.FinishCommand.Execute(null);
        ((DevicesPage)desk.Navigator.Current).SyncNowCommand.Execute(null);
        var showing = Assert.IsType<SyncPage>(desk.Navigator.Current);
        await Until(() => showing.ShowsCode || showing.IsConnected);
        camera.Code = TestDevice.Nearby(showing.Code);
        ((DevicesPage)phone.Navigator.Current).SyncNowCommand.Execute(null);
        var visiting = Assert.IsType<SyncPage>(phone.Navigator.Current);
        await Until(() => visiting.Comparison is not null && showing.Comparison is not null);
        Save(window, $"{language}-24-sync-decide");
        Save(screen, $"phone-{language}-22-sync-decide");

        visiting.Comparison!.KeepBothCommand.Execute(null);
        await Until(() => showing.Comparison is null && TextOf(desk, argument.Id) == TextOf(phone, argument.Id));
        Assert.Contains("carry a claim.", TextOf(desk, argument.Id), StringComparison.Ordinal);
        Assert.Contains("speak for a claim.", TextOf(desk, argument.Id), StringComparison.Ordinal);
        await Until(() => phone.Sync.IsUpToDate(desk.Settings.Current.DeviceId));
        Save(window, $"{language}-25-synced");
        Save(screen, $"phone-{language}-23-synced");
        window.Close();
        screen.Close();
    });

    [Fact]
    public Task What_is_open_follows_the_other_device() => Run(async () =>
    {
        Texts.Use("en");
        using var desk = this.Create("Desk", out _);
        using var phone = this.Create("Pixel 9", out var camera, isPhone: true);
        Begin(desk);
        Begin(phone);
        var note = desk.Open.Notebook.Save(new Note { Name = "Menhir", Text = "A standing stone." });
        await LinkAsync(desk, phone, camera);
        await this.KeepConnectedAsync(desk, phone, camera);

        desk.ShowNote(note.Id);
        ReaderIn(desk).Cards.WriteCommand.Execute(null);
        this.Rewrite(phone, note.Id, "A standing stone.\n\nFound in Brittany.");
        await Until(() => ReaderIn(desk).Note.Text.Contains("Brittany", StringComparison.Ordinal));
        Assert.Single(ReaderIn(desk).Cards.Drafts);

        ReaderIn(desk).EditCommand.Execute(null);
        var editor = (NoteEditor)((NotesPage)desk.Navigator.Current!).Pane!;
        editor.Text = "A tall standing stone.\n\nFound in Brittany.";
        this.Rewrite(phone, note.Id, "A standing stone.\n\nFound in Brittany.\n\nSee Carnac.");
        await Until(() => editor.Text.EndsWith("See Carnac.", StringComparison.Ordinal));
        Assert.StartsWith("A tall standing stone.", editor.Text, StringComparison.Ordinal);
        await Until(() => TextOf(phone, note.Id) == editor.Text);

        editor.FinishCommand.Execute(null);
        phone.Open.Delete(note.Id);
        await Until(() => ((NotesPage)desk.Navigator.Current).HasNothingOpen);
        Assert.Empty(desk.Open.Notebook.All);
    });

    [Theory]
    [InlineData("en", true, 1280, 840)]
    [InlineData("de", false, 390, 780)]
    public Task A_note_that_waits_for_a_decision_is_shown_in_the_notes(string language, bool isDark, int width, int height) => Run(() =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        using var workspace = this.Create("Desk", out _);
        Begin(workspace);
        var window = Show(workspace, width, height);
        var herring = Fill(workspace.Open.Notebook);
        var versions = workspace.Open.Versions;
        versions.TakeOver(OtherVersions.Create(herring.Id, "Pixel 9", herring with { Name = "Red herring (fish)", Text = herring.Text.Replace("more interesting", "funnier", StringComparison.Ordinal), Links = herring.Links.Take(3).ToList() }));
        workspace.ShowNote(herring.Id);
        Save(window, $"{language}-{width}-26-to-decide");

        ReaderIn(workspace).CompareCommand.Execute(null);
        var page = (NotesPage)workspace.Navigator.Current!;
        Save(window, $"{language}-{width}-27-compare");
        Assert.IsType<Comparison>(page.Pane).TakeTheirsCommand.Execute(null);
        Assert.Equal("Red herring (fish)", ReaderIn(workspace).Name);
        Assert.Equal(3, ReaderIn(workspace).Note.Links.Count);
        Assert.False(page.HasToDecide);

        versions.TakeOver(OtherVersions.Create(herring.Id, "Pixel 9", null));
        page.Refresh();
        page.DecideCommand.Execute(null);
        Save(window, $"{language}-{width}-28-compare-deleted");
        Assert.True(workspace.GoBack());
        page.DecideCommand.Execute(null);
        ((Comparison)page.Pane).TakeTheirsCommand.Execute(null);
        Assert.Null(workspace.Open.Notebook.Find(herring.Id));
        Assert.Empty(versions.All);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task A_code_ends_after_some_minutes_and_the_page_offers_a_new_one() => Run(async () =>
    {
        Texts.Use("en");
        using var desk = this.Create("Desk", out _);
        Begin(desk);
        var page = new LinkPage(desk);
        desk.Navigator.Go(page);
        page.ShowCodeCommand.Execute(null);
        await Until(() => page.ShowsCode);
        var old = page.Code;

        this.clock.Pass(TimeSpan.FromMinutes(6));
        await Until(() => page.Outcome == LinkOutcome.Expired);
        Assert.False(page.ShowsCode);
        page.ShowCodeCommand.Execute(null);
        await Until(() => page.ShowsCode);
        Assert.NotEqual(old, page.Code);
    });

    [Fact]
    public Task Without_a_tunnel_the_code_still_works_nearby() => Run(async () =>
    {
        Texts.Use("en");
        using var desk = this.Create("Desk", out _);
        Begin(desk);
        var page = new LinkPage(desk);
        desk.Navigator.Go(page);
        page.ShowCodeCommand.Execute(null);
        await Until(() => page.CanOpenTunnel);

        var refusing = page.UseInternetCommand.ExecuteAsync(null);
        await Until(() => desk.Dialogs.Current is not null);
        desk.Dialogs.Current!.No();
        await refusing;
        Assert.Null(desk.Tunnels.Installed);

        // What gets installed here is no real program, so it cannot open a tunnel.
        var agreeing = page.UseInternetCommand.ExecuteAsync(null);
        await Until(() => desk.Dialogs.Current is not null);
        desk.Dialogs.Current.Yes();
        await agreeing;
        Assert.Equal("2099.1.0", desk.Tunnels.Installed);
        Assert.Equal(CodeReach.Near, page.Reach);
        Assert.True(desk.Activity.IsProblem);
    });

    [Fact]
    public Task A_wrong_code_is_explained() => Run(async () =>
    {
        Texts.Use("en");
        using var phone = this.Create("Pixel 9", out var camera, isPhone: true);
        Begin(phone);
        camera.Code = "https://kram.example";

        await new DevicesPage(phone).ScanCodeCommand.ExecuteAsync(null);

        Assert.Equal(Texts.Get("sync.NotACode"), phone.Activity.Notice);
    });

    private static async Task LinkAsync(Workspace desk, Workspace phone, TestPlatform camera)
    {
        var page = new LinkPage(desk);
        desk.Navigator.Go(page);
        var showing = page.ShowCodeCommand.ExecuteAsync(null);
        await Until(() => page.ShowsCode);
        camera.Code = TestDevice.Nearby(page.Code);
        var scanning = new DevicesPage(phone).ScanCodeCommand.ExecuteAsync(null);
        await Until(() => desk.Dialogs.Current is not null);
        desk.Dialogs.Current!.Yes();
        await scanning;
        await showing;
        Assert.True(page.IsLinked);
    }

    private static string TextOf(Workspace workspace, string id) => workspace.Open.Notebook.Find(id)?.Text ?? string.Empty;

    private static async Task Until(Func<bool> isReached)
    {
        var start = Environment.TickCount64;
        while (!isReached())
        {
            Assert.True(Environment.TickCount64 - start < Patience.TotalMilliseconds, "It took too long.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    // The phone keeps visiting while the computer may look at any page.
    private async Task KeepConnectedAsync(Workspace desk, Workspace phone, TestPlatform camera)
    {
        using var door = desk.Sync.Start().OpenDoor();
        camera.Code = TestDevice.Nearby(door.Code);
        var page = new SyncPage(phone);
        phone.Navigator.Go(page);
        _ = page.StartAsync();
        await Until(() => page.IsConnected);
        this.clock.Pass(TimeSpan.FromSeconds(1));
    }

    private void Rewrite(Workspace workspace, string id, string text)
    {
        this.clock.Pass(TimeSpan.FromSeconds(1));
        workspace.Open.Notebook.Save(workspace.Open.Notebook.Find(id)! with { Text = text });
    }

    private Workspace Create(string name, out TestPlatform platform, bool isPhone = false)
    {
        var home = Path.Combine(this.folder, name);
        platform = new TestPlatform(home, name, isPhone, name);
        return new Workspace(platform, new ChosenFolder(Path.Combine(home, "chosen")), this.llama.Open(Path.Combine(home, "models"), this.clock), this.http, this.clock);
    }
}
