using Kram.App.Devices;
using Kram.App.Foundation;
using Kram.App.Notes;
using Kram.App.Opening;
using Kram.App.Settings;
using Kram.App.Updating;
using Kram.App.Welcome;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Models;
using Kram.Core.Opening;

namespace Kram.App.Frame;

public sealed class Workspace : IDisposable
{
    private OpenKram? open;
    private SyncDesk? sync;
    private int toDecide;

    public Workspace(IPlatform platform, Folders folders, LlamaCpp llama, HttpClient http, TimeProvider time)
    {
        this.Platform = platform;
        this.Folders = folders;
        this.Hinkelstein = new Hinkelstein(platform.WayToHinkelstein);
        this.Time = time;
        this.Settings = new SettingsFile(platform.DataFolder);
        this.Models = new ModelDesk(llama, http, this.Activity, time);
        this.Tunnels = new TunnelDesk(this, http);
        this.Updates = new UpdateDesk(this);
        this.Door = new Door(Path.Combine(platform.DataFolder, "door.json"));
    }

    public event EventHandler? Opened;

    public event EventHandler? WaitingChanged;

    public IPlatform Platform { get; }

    public Folders Folders { get; }

    public Hinkelstein Hinkelstein { get; }

    public TimeProvider Time { get; }

    public SettingsFile Settings { get; }

    public ModelDesk Models { get; }

    public TunnelDesk Tunnels { get; }

    public UpdateDesk Updates { get; }

    public Door Door { get; }

    public Navigator Navigator { get; } = new();

    public Dialogs Dialogs { get; } = new();

    public Activity Activity { get; } = new();

    public bool IsOpen => this.open is not null;

    public OpenKram Open => this.open ?? throw new InvalidOperationException("Kram is closed.");

    public SyncDesk Sync => this.sync ?? throw new InvalidOperationException("Kram is closed.");

    public void Start()
    {
        this.Navigator.Start(this.Door.IsNew ? new WelcomePage(this) : new ClosedPage(this));
    }

    // The key now belongs to this workspace.
    public void Enter(SealingKey key)
    {
        this.open = new OpenKram(this.Platform.DataFolder, key, this.Settings, this.Models, this.Time);
        this.Models.Open(this.open.Service);
        this.open.WaitingChanged += (_, _) => this.WaitingChanged?.Invoke(this, EventArgs.Empty);
        this.open.Shared.Looking += (_, _) => this.Navigator.Current?.Hold();
        this.open.Shared.Received += (_, _) => this.Receive();
        this.toDecide = this.open.ToDecide.Count;
        this.sync = new SyncDesk(this.open, this.Platform, this.Settings.Current.DeviceId, this.Time);
        this.sync.StartIfLinked();
        if (this.open.Damaged > 0)
        {
            this.Activity.Warn(Texts.Format("problem.damaged", this.open.Damaged));
        }
    }

    public void ShowNotes()
    {
        this.Navigator.Start(new NotesPage(this));
        this.Opened?.Invoke(this, EventArgs.Empty);
    }

    public void ShowNote(string id)
    {
        var page = new NotesPage(this);
        this.Navigator.Start(page);
        page.Show(id);
    }

    // For the back button of a phone. False if Kram itself should step into the background.
    public bool GoBack()
    {
        if (this.Dialogs.Current is { } question)
        {
            question.No();
            return true;
        }

        if (this.Activity.IsBusy)
        {
            this.Activity.Cancel();
            return true;
        }

        if (this.Navigator.Current?.GoBack() == true)
        {
            return true;
        }

        var canGoBack = this.Navigator.CanGoBack;
        this.Navigator.Back();
        return canGoBack;
    }

    public void Dispose()
    {
        this.Navigator.Current?.Leave();
        this.Models.Dispose();
        this.sync?.Dispose();
        this.open?.Dispose();
        this.open = null;
    }

    private void Receive()
    {
        this.Navigator.Current?.Receive();
        var before = this.toDecide;
        this.toDecide = this.Open.ToDecide.Count;
        if (this.toDecide > before && this.Navigator.Current is not SyncPage)
        {
            this.Activity.Tell(Texts.Format("compare.waiting", this.toDecide));
        }
    }
}
