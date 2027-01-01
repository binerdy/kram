using Android.Content;
using Kram.App.Foundation;
using Kram.Core.Opening;

namespace Kram.Android;

internal sealed class AndroidPlatform(KramApplication application) : IPlatform
{
    public bool IsPhone => true;

    public string DataFolder => FolderOf(application);

    public string ModelFolder => Path.Combine(this.DataFolder, "models");

    public IReadOnlyList<string> OtherModelFolders => [];

    public IReminder Reminder { get; } = new AndroidReminder(application);

    public IWayToHinkelstein WayToHinkelstein { get; } = new CredentialManagerWay(application);

    // Android would otherwise copy the files into the cloud.
    public static string FolderOf(Context context) => context.NoBackupFilesDir!.AbsolutePath;

    public void ChooseHinkelstein()
    {
        if (application.Screen is { } screen)
        {
            CredentialManagerWay.Choose(screen);
        }
    }

    public void ShowFolder(string path)
    {
        // No other app can look into the folder of Kram.
    }
}
