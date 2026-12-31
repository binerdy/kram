using System.Diagnostics;
using Kram.App.Foundation;

namespace Kram.Desktop;

internal sealed class DesktopPlatform : IPlatform
{
    public string DataFolder => DesktopFolders.Data;

    public string ModelFolder => DesktopFolders.Models;

    public IReadOnlyList<string> OtherModelFolders => DesktopFolders.OtherModels;

    public IReminder Reminder { get; } = new WindowsReminder();

    public void ShowFolder(string path)
    {
        Directory.CreateDirectory(path);
        using var explorer = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
