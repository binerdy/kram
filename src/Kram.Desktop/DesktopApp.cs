using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Kram.Desktop;

internal sealed class DesktopApp : App.App
{
    private static readonly Uri IconAddress = new UriBuilder("avares", "Kram") { Path = "Assets/Kram.ico" }.Uri;

    // Null while only the reminder is shown.
    public static SingleInstance? Instance { get; set; }

    public static Func<Window>? CreateReminder { get; set; }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (this.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        desktop.MainWindow ??= CreateReminder?.Invoke();
        if (desktop.MainWindow is { } window)
        {
            using var icon = AssetLoader.Open(IconAddress);
            window.Icon = new WindowIcon(icon);
            Instance?.Knocked += (_, _) => Dispatcher.UIThread.Post(() => BringToFront(window));
        }
    }

    private static void BringToFront(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }
}
