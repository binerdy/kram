using Kram.Core.Opening;
using Kram.Core.Syncing;

namespace Kram.App.Foundation;

// Everything that differs between one kind of device and another.
public interface IPlatform
{
    // A phone has a small screen, runs no AI and keeps its files to itself.
    bool IsPhone { get; }

    // What the other devices call this one.
    string DeviceName { get; }

    string DataFolder { get; }

    string ModelFolder { get; }

    // Where other apps may already keep the same models.
    IReadOnlyList<string> OtherModelFolders { get; }

    IReminder Reminder { get; }

    IWayToHinkelstein WayToHinkelstein { get; }

    IUpdater Updater { get; }

    int SyncPort => SyncHub.DefaultPort;

    bool CanScanCodes => false;

    // Only phones let several apps answer for passkeys, so there the person has to choose Hinkelstein once.
    void ChooseHinkelstein()
    {
    }

    // Null if the person closed the camera.
    Task<string?> ScanCodeAsync(CancellationToken cancellation) => Task.FromResult<string?>(null);

    // Some phones let an app talk to devices in the same network only if the person agrees.
    Task AllowNetworkAsync() => Task.CompletedTask;

    // Tells whether this company signed the program and nobody changed it since. Phones run no other programs.
    bool IsFrom(string publisher, string program) => false;

    // Opens the folder where people look at their files.
    void ShowFolder(string path);
}
