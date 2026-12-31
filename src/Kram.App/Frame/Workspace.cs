using Kram.App.Foundation;
using Kram.App.Notes;
using Kram.App.Opening;
using Kram.App.Settings;
using Kram.App.Welcome;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Models;
using Kram.Core.Opening;

namespace Kram.App.Frame;

public sealed class Workspace : IDisposable
{
    private OpenKram? open;

    public Workspace(IPlatform platform, Folders folders, Ollama ollama, Hinkelstein hinkelstein, TimeProvider time)
    {
        this.Platform = platform;
        this.Folders = folders;
        this.Hinkelstein = hinkelstein;
        this.Time = time;
        this.Settings = new SettingsFile(platform.DataFolder);
        this.Models = new ModelDesk(ollama, this.Settings);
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

    public Door Door { get; }

    public Navigator Navigator { get; } = new();

    public Dialogs Dialogs { get; } = new();

    public Activity Activity { get; } = new();

    public bool IsOpen => this.open is not null;

    public OpenKram Open => this.open ?? throw new InvalidOperationException("Kram is closed.");

    public void Start()
    {
        _ = this.Models.LookAsync();
        this.Navigator.Start(this.Door.IsNew ? new WelcomePage(this) : new ClosedPage(this));
    }

    // The key now belongs to this workspace.
    public void Enter(SealingKey key)
    {
        this.open = new OpenKram(this.Platform.DataFolder, key, this.Settings, this.Models, this.Time);
        this.open.WaitingChanged += (_, _) => this.WaitingChanged?.Invoke(this, EventArgs.Empty);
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

    public void Dispose()
    {
        this.Navigator.Current?.Leave();
        this.open?.Dispose();
        this.open = null;
    }
}
