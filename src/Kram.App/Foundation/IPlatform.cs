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

    // Only phones let several apps answer for passkeys, so there the person has to choose Hinkelstein once.
    void ChooseHinkelstein()
    {
    }

    // Opens the folder where people look at their files.
    void ShowFolder(string path);
}
