using Kram.App.Foundation;

namespace Kram.Tests.Support;

internal sealed class TestPlatform(string folder) : IPlatform, IReminder
{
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
