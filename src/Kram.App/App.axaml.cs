using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Settings;
using Kram.Core.Models;

namespace Kram.App;

public class App : Application
{
    private static readonly TimeSpan UpdateCheckInterval = TimeSpan.FromMinutes(10);

    // Phones may throw a view away and ask for a new one, so the app keeps track of the latest.
    private ContentControl? view;

    // Set by the program of each platform before the app starts.
    public static Func<IPlatform>? CreatePlatform { get; set; }

    public Workspace? Workspace { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        this.DataTemplates.AddRange(BuiltInExtras.All.SelectMany(extra => extra.Views));
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (CreatePlatform is not null)
        {
            this.Open(CreatePlatform());
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void LookForUpdates(Workspace workspace)
    {
        _ = workspace.Updates.LookIfDueAsync();
        DispatcherTimer.Run(
            () =>
            {
                _ = workspace.Updates.LookIfDueAsync();
                return true;
            },
            UpdateCheckInterval);
    }

    private void Open(IPlatform platform)
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Kram");
        var models = new ModelFolder(platform.ModelFolder, http, ModelCatalog.Current, platform.OtherModelFolders);
        var llama = new LlamaCpp(models, new LlamaRunner(), TimeProvider.System);
        var workspace = new Workspace(platform, new Folders(() => TopLevel.GetTopLevel(this.view)?.StorageProvider), llama, http, TimeProvider.System);
        this.Workspace = workspace;
        Texts.IsOnPhone = platform.IsPhone;
        Texts.Use(workspace.Settings.Current.Language);
        this.UseTheme(workspace.Settings.Current.Theme);
        workspace.Start();

        switch (this.ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                var window = new MainWindow { Content = this.ShowIn(workspace) };
                window.Closing += (_, _) => workspace.Navigator.Current?.Leave();
                desktop.Exit += (_, _) => workspace.Dispose();
                desktop.MainWindow = window;
                break;
            case IActivityApplicationLifetime phone:
                phone.MainViewFactory = () => this.ShowIn(workspace);
                break;
        }

        workspace.Settings.Changed += (_, _) => this.ApplySettings(workspace);
        LookForUpdates(workspace);
    }

    private ContentControl ShowIn(Workspace workspace)
    {
        this.view = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        TopLevel.SetAutoSafeAreaPadding(this.view, false);
        this.Draw(workspace);
        return this.view;
    }

    private void Draw(Workspace workspace) => this.view?.Content = new MainView { DataContext = new MainFrame(workspace) };

    private void ApplySettings(Workspace workspace)
    {
        this.UseTheme(workspace.Settings.Current.Theme);
        var before = Texts.Culture;
        Texts.Use(workspace.Settings.Current.Language);
        if (!Equals(before, Texts.Culture))
        {
            workspace.Navigator.Start(new SettingsPage(workspace));
            this.Draw(workspace);
        }
    }

    private void UseTheme(AppTheme theme) => this.RequestedThemeVariant = theme switch
    {
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };
}
