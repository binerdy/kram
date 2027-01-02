using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Settings;
using Kram.Core.Updates;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class UpdateDeskTests : IDisposable
{
    private const string Newer = "2027-02-03.9";

    private readonly string folder = Directory.CreateTempSubdirectory("kram-update-desk").FullName;
    private readonly FakeLlama llama = new();
    private readonly TestClock clock = new();
    private readonly HttpClient http = new(new FakeGitHub());

    public void Dispose()
    {
        this.llama.Dispose();
        this.http.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Fact]
    public Task Kram_looks_once_a_day_and_only_if_it_may() => Run(async () =>
    {
        using var workspace = this.Create(out var updater);

        await workspace.Updates.LookIfDueAsync();
        await workspace.Updates.LookIfDueAsync();
        Assert.Equal(1, updater.Searches);
        Assert.False(workspace.Updates.HasNews);

        updater.Newest = Newer;
        this.clock.PassDays(1);
        await workspace.Updates.LookIfDueAsync();
        Assert.Equal(2, updater.Searches);
        Assert.True(workspace.Updates.HasNews);
        Assert.False(updater.IsInstalled);

        new SettingsPage(workspace).LooksForUpdates = false;
        this.clock.PassDays(1);
        await workspace.Updates.LookIfDueAsync();
        Assert.Equal(2, updater.Searches);
    });

    [Fact]
    public Task Without_internet_it_stays_quiet_and_tries_again() => Run(async () =>
    {
        using var workspace = this.Create(out var updater);
        updater.Problem = new HttpRequestException("Offline");

        await workspace.Updates.LookIfDueAsync();
        Assert.False(workspace.Activity.HasNotice);

        await workspace.Updates.LookIfDueAsync();
        Assert.Equal(2, updater.Searches);
    });

    [Fact]
    public Task A_forged_update_is_reported_and_not_offered() => Run(async () =>
    {
        using var workspace = this.Create(out var updater);
        updater.Problem = new UpdateException("forged");

        await workspace.Updates.LookIfDueAsync();

        Assert.False(workspace.Updates.HasNews);
        Assert.Equal(Texts.Get("problem.update"), workspace.Activity.Notice);
    });

    [Theory]
    [InlineData("en", false, 1100, 800)]
    [InlineData("de", true, 400, 860)]
    public Task A_new_version_is_installed_only_after_a_yes(string language, bool isPhone, int width, int height) => Run(async () =>
    {
        Texts.Use(language);
        using var workspace = this.Create(out var updater, isPhone);
        Begin(workspace);
        updater.Newest = Newer;
        await workspace.Updates.LookIfDueAsync();
        var window = Show(workspace, width, height);
        Save(window, $"{language}-update-offered");
        workspace.Navigator.Start(new SettingsPage(workspace));
        Dispatcher.UIThread.RunJobs();
        window.GetVisualDescendants().OfType<SettingsView>().Single().FindDescendantOfType<ScrollViewer>()!.ScrollToEnd();
        Save(window, $"{language}-update-settings");

        var installing = workspace.Updates.InstallAsync();
        Save(window, $"{language}-update-question");
        workspace.Dialogs.Current!.No();
        await installing;
        Assert.False(updater.IsInstalled);

        installing = workspace.Updates.InstallAsync();
        workspace.Dialogs.Current.Yes();
        await installing;
        Assert.True(updater.IsInstalled);
        window.Close();
    });

    private Workspace Create(out FakeUpdater updater, bool isPhone = false)
    {
        var platform = new TestPlatform(this.folder, $"kram-update-{Guid.NewGuid():N}", isPhone);
        updater = platform.Updates;
        return new Workspace(platform, new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
    }
}
