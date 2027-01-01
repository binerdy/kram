using Kram.Core.Opening;

namespace Kram.App.Foundation;

// Everything that differs between one kind of device and another.
public interface IPlatform
{
    // A phone has a small screen, runs no AI and keeps its files to itself.
    bool IsPhone { get; }

    string DataFolder { get; }

    string ModelFolder { get; }

    // Where other apps may already keep the same models.
    IReadOnlyList<string> OtherModelFolders { get; }

    IReminder Reminder { get; }

    IWayToHinkelstein WayToHinkelstein { get; }

    // Opens the folder where people look at their files.
    void ShowFolder(string path);
}
