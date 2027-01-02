using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Devices;
using Kram.App.Foundation;
using Kram.App.Notes;
using Kram.App.Overview;
using Kram.App.Remembering;
using Kram.App.Settings;
using Kram.App.Updating;

namespace Kram.App.Frame;

public sealed partial class MainFrame : ObservableObject
{
    private readonly Workspace workspace;
    private bool isFollowing;

    public MainFrame(Workspace workspace)
    {
        this.workspace = workspace;
        this.Sections =
        [
            new Section(Texts.Get("notes.title"), "IconNotes", typeof(NotesPage), () => new NotesPage(workspace)),
            new Section(Texts.Get("overview.title"), "IconOverview", typeof(OverviewPage), () => new OverviewPage(workspace)),
            new Section(Texts.Get("cards.title"), "IconCards", typeof(CardsPage), () => new CardsPage(workspace)),
            new Section(Texts.Get("devices.title"), "IconDevices", typeof(DevicesPage), () => new DevicesPage(workspace)),
            new Section(Texts.Get("settings.title"), "IconSettings", typeof(SettingsPage), () => new SettingsPage(workspace)),
        ];
        this.Navigator.PropertyChanged += (_, _) => this.Follow();
        workspace.Opened += (_, _) => this.Follow();
        workspace.WaitingChanged += (_, _) => this.Count();
        this.Follow();
    }

    public Navigator Navigator => this.workspace.Navigator;

    public Dialogs Dialogs => this.workspace.Dialogs;

    public Activity Activity => this.workspace.Activity;

    public UpdateDesk Updates => this.workspace.Updates;

    public IReadOnlyList<Section> Sections { get; }

    [ObservableProperty]
    public partial Section? Section { get; set; }

    [ObservableProperty]
    public partial bool ShowsSections { get; private set; }

    [ObservableProperty]
    public partial string Waiting { get; private set; } = string.Empty;

    partial void OnSectionChanged(Section? value)
    {
        if (!this.isFollowing && value is not null)
        {
            this.Navigator.Start(value.Create());
        }
    }

    private void Follow()
    {
        this.isFollowing = true;
        this.Section = this.Sections.FirstOrDefault(section => section.RootPage == this.Navigator.Root?.GetType());
        this.ShowsSections = this.workspace.IsOpen && this.Section is not null;
        this.Count();
        this.isFollowing = false;
    }

    private void Count()
    {
        var waiting = this.workspace.IsOpen ? this.workspace.Open.Today.Count : 0;
        this.Waiting = waiting > 0 ? Texts.Format("cards.waitingShort", waiting) : string.Empty;
    }
}
