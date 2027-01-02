using Kram.App.Foundation;
using Kram.Core.Opening;

namespace Kram.Tests.Support;

internal sealed class TestPlatform(string folder, string pipe, bool isPhone = false, string name = "Test") : IPlatform, IReminder
{
    public bool IsPhone => isPhone;

    public IWayToHinkelstein WayToHinkelstein { get; } = new HinkelsteinPipe(pipe);

    public string DeviceName => name;

    public int SyncPort => 0;

    public bool CanScanCodes => isPhone;

    // What the camera sees next.
    public string? Code { get; set; }

    public string DataFolder => folder;

    public string ModelFolder => Path.Combine(folder, "models");

    public IReadOnlyList<string> OtherModelFolders => [];

    public IReminder Reminder => this;

    public FakeUpdater Updates { get; } = new();

    public IUpdater Updater => this.Updates;

    public TimeOnly? RemindsAt { get; private set; }

    public Task TurnOnAsync(TimeOnly time)
    {
        this.RemindsAt = time;
        return Task.CompletedTask;
    }

    public Task TurnOffAsync()
    {
        this.RemindsAt = null;
        return Task.CompletedTask;
    }

    public Task<string?> ScanCodeAsync(CancellationToken cancellation) => Task.FromResult(this.Code);

    public bool IsFrom(string publisher, string program) => true;

    public void ShowFolder(string path)
    {
        // Nobody looks at folders during a test.
    }
}
