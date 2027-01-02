using Android.Content;
using Android.Provider;
using Kram.App.Foundation;
using Kram.Core.Opening;

namespace Kram.Android;

internal sealed class AndroidPlatform(KramApplication application) : IPlatform
{
    public bool IsPhone => true;

    public string DeviceName => Settings.Global.GetString(application.ContentResolver, "device_name") ?? global::Android.OS.Build.Model ?? "Android";

    public bool CanScanCodes => true;

    public string DataFolder => FolderOf(application);

    public string ModelFolder => Path.Combine(this.DataFolder, "models");

    public IReadOnlyList<string> OtherModelFolders => [];

    public IReminder Reminder { get; } = new AndroidReminder(application);

    public IWayToHinkelstein WayToHinkelstein { get; } = new CredentialManagerWay(application);

    public IUpdater Updater { get; } = new AndroidUpdater(application);

    // Android would otherwise copy the files into the cloud.
    public static string FolderOf(Context context) => context.NoBackupFilesDir!.AbsolutePath;

    public void ChooseHinkelstein()
    {
        if (application.Screen is { } screen)
        {
            CredentialManagerWay.Choose(screen);
        }
    }

    public Task<string?> ScanCodeAsync(CancellationToken cancellation) =>
        application.Screen is { } screen ? CodeScanner.ScanAsync(screen, cancellation) : Task.FromResult<string?>(null);

    // Since Android 17, apps may not talk to devices in the same network without this. Over the internet it works anyway.
    public async Task AllowNetworkAsync()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(37) && application.Screen is { } screen)
        {
            await screen.AskForAsync(global::Android.Manifest.Permission.AccessLocalNetwork);
        }
    }

    public void ShowFolder(string path)
    {
        // No other app can look into the folder of Kram.
    }
}
