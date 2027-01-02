using System.Diagnostics;
using Kram.App.Foundation;
using Kram.Core.Opening;
using Kram.Desktop.Windows;

namespace Kram.Desktop;

internal sealed class DesktopPlatform : IPlatform
{
    public bool IsPhone => false;

    public string DeviceName => Environment.MachineName;

    public string DataFolder => DesktopFolders.Data;

    public string ModelFolder => DesktopFolders.Models;

    public IReadOnlyList<string> OtherModelFolders => DesktopFolders.OtherModels;

    public IReminder Reminder { get; } = new WindowsReminder();

    public IWayToHinkelstein WayToHinkelstein { get; } = new HinkelsteinPipe();

    public IUpdater Updater { get; } = new DesktopUpdater();

    public bool IsFrom(string publisher, string program) => OperatingSystem.IsWindows() && ProgramSignature.IsFrom(publisher, program);

    public void ShowFolder(string path)
    {
        Directory.CreateDirectory(path);
        using var explorer = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
