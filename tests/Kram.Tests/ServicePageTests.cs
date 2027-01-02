using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Settings;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class ServicePageTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-service").FullName;
    private readonly FakeLlama llama = new();
    private readonly FakeService service = new();
    private readonly TestClock clock = new();
    private readonly HttpClient http;

    public ServicePageTests() => this.http = new HttpClient(this.service);

    public void Dispose()
    {
        this.llama.Dispose();
        this.http.Dispose();
        this.service.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Fact]
    public Task A_connected_service_drafts_cards_until_this_computer_has_to() => Run(async () =>
    {
        Texts.Use("en");
        Texts.IsOnPhone = false;
        using var workspace = new Workspace(new TestPlatform(this.folder, "kram-service"), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        var note = Fill(workspace.Open.Notebook);
        var settings = new SettingsPage(workspace);
        workspace.Navigator.Start(settings);
        var window = Show(workspace, 1280, 1500);

        await settings.ConnectServiceCommand.ExecuteAsync(null);
        Assert.Equal(Texts.Get("service.incomplete"), workspace.Activity.Notice);
        (settings.ServiceAddress, settings.ServiceModel, settings.ServiceKey) = ("https://ai.test/school/v1", "default", "wrong");
        Save(window, "en-50-service");
        await settings.ConnectServiceCommand.ExecuteAsync(null);
        Assert.Equal(Texts.Get("models.KeyRefused"), workspace.Activity.Notice);
        Assert.False(settings.HasService);

        settings.ServiceKey = FakeService.Key;
        await settings.ConnectServiceCommand.ExecuteAsync(null);
        Assert.True(settings.HasService);
        Assert.Empty(settings.ServiceKey);
        Assert.DoesNotContain(this.service.Asked, asked => asked.Contains("herring", StringComparison.OrdinalIgnoreCase));
        await settings.SetUpModelsCommand.ExecuteAsync(null);
        Save(window, "en-51-service-connected");

        this.service.Answer = Card("There?");
        this.llama.Answer = Card("Here?");
        workspace.ShowNote(note.Id);
        var cards = ReaderIn(workspace).Cards;
        await cards.DraftCommand.ExecuteAsync(null);
        this.service.IsOffline = true;
        await cards.DraftCommand.ExecuteAsync(null);
        Save(window, "en-52-service-took-over");

        Assert.Equal(["There?", "Here?"], cards.Drafts.Select(draft => draft.Question));
        Assert.Equal("The AI did not answer. The AI on this computer took over.", workspace.Activity.Notice);

        settings.DisconnectServiceCommand.Execute(null);
        Assert.Same(workspace.Models.Llama, workspace.Models.Assistant);
    });

    [Fact]
    public Task A_phone_drafts_cards_with_the_service_alone() => Run(async () =>
    {
        Texts.Use("en");
        Texts.IsOnPhone = true;
        using var workspace = new Workspace(new TestPlatform(this.folder, "kram-service", isPhone: true), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        var note = Fill(workspace.Open.Notebook);
        workspace.ShowNote(note.Id);
        ReaderIn(workspace).SetUpModelCommand.Execute(null);
        var settings = Assert.IsType<SettingsPage>(workspace.Navigator.Current);
        var window = Show(workspace, 390, 1500);
        (settings.ServiceAddress, settings.ServiceModel, settings.ServiceKey) = ("https://ai.test/school/v1", "default", FakeService.Key);
        Save(window, "phone-en-50-service");
        await settings.ConnectServiceCommand.ExecuteAsync(null);

        this.service.Answer = Card("There?");
        workspace.ShowNote(note.Id);
        await ReaderIn(workspace).Cards.DraftCommand.ExecuteAsync(null);
        Assert.Equal("There?", Assert.Single(ReaderIn(workspace).Cards.Drafts).Question);

        this.service.IsOffline = true;
        await ReaderIn(workspace).Cards.DraftCommand.ExecuteAsync(null);
        Assert.Equal(Texts.Get("models.NoAnswer"), workspace.Activity.Notice);
    });

    private static string Card(string question) => $$"""{"cards":[{"question":"{{question}}","solution":"Yes."}]}""";
}
