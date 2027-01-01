using System.Diagnostics;
using Avalonia;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Remembering;
using Kram.App.Settings;
using Kram.Core.Remembering;
using Velopack;

namespace Kram.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var setup = VelopackApp.Build();
        if (OperatingSystem.IsWindows())
        {
            setup.OnBeforeUninstallFastCallback(_ => ForgetReminder());
        }

        setup.Run();
        if (args.Contains(WindowsReminder.Argument))
        {
            Remind(args);
            return;
        }

        using var instance = SingleInstance.TryClaim();
        if (instance is not null)
        {
            DesktopApp.Instance = instance;
            App.App.CreatePlatform = () => new DesktopPlatform();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
    }

    // The previewer of the editor calls this by name.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<DesktopApp>().UsePlatformDetect().WithInterFont();

    private static void ForgetReminder()
    {
        try
        {
            new WindowsReminder().TurnOffAsync().GetAwaiter().GetResult();
        }
        catch (IOException)
        {
            // It was never turned on.
        }
    }

    private static void Remind(string[] args)
    {
        var today = Schedule.DayOf(TimeProvider.System.GetUtcNow(), TimeZoneInfo.Local);
        var waiting = WaitingCards.Read(Path.Combine(DesktopFolders.Data, OpenKram.WaitingFile)).CountOn(today);
        if (waiting > 0)
        {
            Texts.Use(new SettingsFile(DesktopFolders.Data).Current.Language);
            DesktopApp.CreateReminder = () => new ReminderWindow(waiting, () => Process.Start(Environment.ProcessPath!)?.Dispose());
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
    }
}
