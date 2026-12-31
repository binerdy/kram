using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Settings;
using Kram.Core.Models;
using Kram.Core.Opening;

namespace Kram.App;

public class App : Application
{
    // Set by the program of each platform before the app starts.
    public static Func<IPlatform>? CreatePlatform { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (CreatePlatform is not null && this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            this.Open(CreatePlatform(), desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void Open(IPlatform platform, IClassicDesktopStyleApplicationLifetime desktop)
    {
        var window = new MainWindow();
        var models = new ModelFolder(platform.ModelFolder, new HttpClient(), ModelCatalog.Current, platform.OtherModelFolders);
        var llama = new LlamaCpp(models, new LlamaRunner(), TimeProvider.System);
        var workspace = new Workspace(platform, new Folders(() => window.StorageProvider), llama, new Hinkelstein(), TimeProvider.System);
        Texts.Use(workspace.Settings.Current.Language);
        this.UseTheme(workspace.Settings.Current.Theme);
        workspace.Start();
        window.Content = new MainView { DataContext = new MainFrame(workspace) };
        window.Closing += (_, _) => workspace.Navigator.Current?.Leave();
        desktop.Exit += (_, _) => workspace.Dispose();
        desktop.MainWindow = window;

        workspace.Settings.Changed += (_, _) =>
        {
            this.UseTheme(workspace.Settings.Current.Theme);
            var before = Texts.Culture;
            Texts.Use(workspace.Settings.Current.Language);
            if (!Equals(before, Texts.Culture))
            {
                workspace.Navigator.Start(new SettingsPage(workspace));
                window.Content = new MainView { DataContext = new MainFrame(workspace) };
            }
        };
    }

    private void UseTheme(AppTheme theme) => this.RequestedThemeVariant = theme switch
    {
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };
}
