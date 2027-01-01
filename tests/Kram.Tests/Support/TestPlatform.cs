using Kram.App.Foundation;
using Kram.Core.Opening;

namespace Kram.Tests.Support;

internal sealed class TestPlatform(string folder, string pipe, bool isPhone = false) : IPlatform, IReminder
{
    public bool IsPhone => isPhone;

    public IWayToHinkelstein WayToHinkelstein { get; } = new HinkelsteinPipe(pipe);

    public string DataFolder => folder;

    public string ModelFolder => Path.Combine(folder, "models");

    public IReadOnlyList<string> OtherModelFolders => [];

    public IReminder Reminder => this;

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

    public void ShowFolder(string path)
    {
        // Nobody looks at folders during a test.
    }
}
