namespace Kram.App.Foundation;

// Everything that differs between one kind of device and another.
public interface IPlatform
{
    string DataFolder { get; }

    string ModelFolder { get; }

    // Where other apps may already keep the same models.
    IReadOnlyList<string> OtherModelFolders { get; }

    IReminder Reminder { get; }

    // Opens the folder where people look at their files.
    void ShowFolder(string path);
}
