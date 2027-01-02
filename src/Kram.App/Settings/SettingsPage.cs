using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Updating;
using Kram.App.Welcome;
using Kram.Core.Exporting;
using Kram.Core.Models;

namespace Kram.App.Settings;

public sealed partial class SettingsPage : Page
{
    private const double Megabyte = 1_000_000;
    private const double Gigabyte = 1000 * Megabyte;

    private static readonly int[] Limits = [10, 20, 30, 50, 100];
    private static readonly int[] Hours = [7, 8, 9, 12, 17, 18, 19, 20, 21];

    private readonly Workspace workspace;

    public SettingsPage(Workspace workspace)
    {
        this.workspace = workspace;
        var settings = workspace.Settings.Current;
        this.Theme = this.Themes.First(option => option.Value == settings.Theme);
        this.Language = this.Languages.First(option => option.Value == settings.Language);
        this.DailyCards = this.DailyLimits.FirstOrDefault(option => option.Value == settings.DailyCards) ?? this.DailyLimits[0];
        this.Reminder = this.Reminders.FirstOrDefault(option => option.Value == settings.ReminderTime) ?? this.Reminders[0];
        this.LooksForUpdates = settings.LooksForUpdates;
        var catalog = workspace.Models.Llama.Folder.Catalog;
        this.Writers = [.. catalog.Writers.Select(model => new Option<LocalModel>($"{model.Name} · {SizeOf(model.File.Size)}", model))];
        var writer = workspace.Models.Writer ?? catalog.SuggestWriter(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);
        this.Writer = this.Writers.First(option => option.Value == writer);
    }

    public override string Title => Texts.Get("settings.title");

    public IReadOnlyList<Option<AppTheme>> Themes { get; } = [.. Enum.GetValues<AppTheme>().Select(theme => new Option<AppTheme>(Texts.Get($"theme.{theme}"), theme))];

    public IReadOnlyList<Option<string?>> Languages { get; } =
        [new Option<string?>(Texts.Get("theme.System"), null), .. Texts.Languages.Select(language => new Option<string?>(language.Value, language.Key))];

    public IReadOnlyList<Option<int>> DailyLimits { get; } = [.. Limits.Select(limit => new Option<int>(Texts.Format("cards.count", limit), limit))];

    public IReadOnlyList<Option<TimeOnly?>> Reminders { get; } =
        [new Option<TimeOnly?>(Texts.Get("reminder.off"), null), .. Hours.Select(hour => new TimeOnly(hour, 0)).Select(time => new Option<TimeOnly?>(time.ToString("t", Texts.Culture), time))];

    [ObservableProperty]
    public partial Option<AppTheme> Theme { get; set; }

    [ObservableProperty]
    public partial Option<string?> Language { get; set; }

    [ObservableProperty]
    public partial Option<int> DailyCards { get; set; }

    [ObservableProperty]
    public partial Option<TimeOnly?> Reminder { get; set; }

    public ModelDesk Models => this.workspace.Models;

    public IReadOnlyList<Option<LocalModel>> Writers { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsSetUp), nameof(Download))]
    public partial Option<LocalModel> Writer { get; set; }

    public string ModelStatus => (this.Models.Writer, this.Models.Service) switch
    {
        ({ } writer, { } service) when this.Models.CanCompare => Texts.Format("models.standby", writer.Name, service.Name),
        ({ } writer, null) when this.Models.CanCompare => Texts.Format("models.ready", writer.Name),
        (_, { } service) => Texts.Format("models.helpBeside", service.Name),
        _ => Texts.Get("models.help"),
    };

    public bool HasModels => this.Models.Writer is not null || this.Models.CanCompare;

    public bool NeedsSetUp => this.Models.Writer != this.Writer.Value || !this.Models.CanCompare;

    public string Download => Texts.Format("models.download", SizeOf(this.Models.Llama.Folder.ToDownload(this.Writer.Value)));

    public bool CanHaveService => this.workspace.IsOpen;

    public bool HasService => this.Models.Service is not null;

    public string ServiceStatus => this.Models.Service is { } service ? Texts.Format("service.ready", service.Name, service.Model) : Texts.Get("service.help");

    [ObservableProperty]
    public partial string ServiceAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ServiceModel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ServiceKey { get; set; } = string.Empty;

    public bool CanHaveExtras => this.workspace.IsOpen;

    public IReadOnlyList<ExtraRow> Extras => this.CanHaveExtras ? [.. this.workspace.Open.Extras.All.Select(extra => new ExtraRow(extra, this.workspace.Open.Extras.IsOn(extra)))] : [];

    public bool OpensWithTouch => this.workspace.Door.Passkey is not null;

    public string TouchStatus => Texts.Get(this.OpensWithTouch ? "settings.touchOn" : "settings.touchOff");

    public bool IsPhone => this.workspace.Platform.IsPhone;

    public UpdateDesk Updates => this.workspace.Updates;

    public string Version => AppVersion.Installed;

    public bool CanUpdate => this.workspace.Platform.Updater.CanUpdate;

    [ObservableProperty]
    public partial bool LooksForUpdates { get; set; }

    public string DataFolder => this.workspace.Platform.DataFolder;

    private string ExportName => $"Kram {this.workspace.Open.Plan.Today:yyyy-MM-dd}";

    public override void Refresh()
    {
        this.Models.PropertyChanged += this.ShowModels;
        this.ShowModels(this, new PropertyChangedEventArgs(null));
    }

    public override void Leave() => this.Models.PropertyChanged -= this.ShowModels;

    private static string SizeOf(long bytes) => bytes < Gigabyte
        ? string.Create(Texts.Culture, $"{bytes / Megabyte:0} MB")
        : string.Create(Texts.Culture, $"{bytes / Gigabyte:0.0} GB");

    partial void OnThemeChanged(Option<AppTheme> value) => this.Change(settings => settings with { Theme = value.Value });

    partial void OnLanguageChanged(Option<string?> value) => this.Change(settings => settings with { Language = value.Value });

    partial void OnDailyCardsChanged(Option<int> value)
    {
        this.Change(settings => settings with { DailyCards = value.Value });
        if (this.workspace.IsOpen)
        {
            this.workspace.Open.NoteWaiting();
        }
    }

    partial void OnLooksForUpdatesChanged(bool value) => this.Change(settings => settings with { LooksForUpdates = value });

    partial void OnReminderChanged(Option<TimeOnly?> value)
    {
        if (value.Value != this.workspace.Settings.Current.ReminderTime)
        {
            _ = this.RemindAsync(value.Value);
        }
    }

    [RelayCommand]
    private Task SetUpModelsAsync() => this.Models.SetUpAsync(this.Writer.Value);

    [RelayCommand]
    private async Task RemoveModelsAsync()
    {
        var question = new Question { Title = Texts.Get("models.removeTitle"), Message = Texts.Get("models.removeHelp"), Accept = Texts.Get("models.remove") };
        if (await this.workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            await this.workspace.Activity.RunAsync("models.removing", this.Models.Llama.RemoveAsync);
            this.ShowModels(this, new PropertyChangedEventArgs(null));
        }
    }

    [RelayCommand]
    private async Task ConnectServiceAsync()
    {
        if (ModelService.ReadAddress(this.ServiceAddress) is not { } address || string.IsNullOrWhiteSpace(this.ServiceModel) || string.IsNullOrWhiteSpace(this.ServiceKey))
        {
            this.workspace.Activity.Warn(Texts.Get("service.incomplete"));
            return;
        }

        var service = new ModelService(address, this.ServiceModel.Trim(), this.ServiceKey.Trim());
        if (await this.workspace.Activity.RunAsync("service.connecting", cancellation => this.Models.ConnectAsync(service, cancellation)))
        {
            (this.ServiceAddress, this.ServiceModel, this.ServiceKey) = (string.Empty, string.Empty, string.Empty);
            this.workspace.Activity.Tell(Texts.Get("service.done"));
        }
    }

    [RelayCommand]
    private void DisconnectService() => this.Models.Disconnect();

    [RelayCommand]
    private void AddOrRemove(ExtraRow row)
    {
        this.workspace.Open.Extras.Set(row.Extra, !row.IsOn);
        this.OnPropertyChanged(nameof(this.Extras));
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (await ConnectPage.ConnectAsync(this.workspace))
        {
            this.OnPropertyChanged(nameof(this.OpensWithTouch));
            this.OnPropertyChanged(nameof(this.TouchStatus));
            this.workspace.Activity.Tell(Texts.Get("connect.done"));
        }
    }

    [RelayCommand]
    private async Task RenewCodeAsync()
    {
        if (await RecoveryCodePage.ForOpenNotesAsync(this.workspace) is { } page)
        {
            this.workspace.Navigator.Go(page);
        }
    }

    [RelayCommand]
    private void ShowDataFolder() => this.workspace.Platform.ShowFolder(this.DataFolder);

    [RelayCommand]
    private async Task ExportAsync()
    {
        var warning = new Question { Title = Texts.Get("export.title"), Message = Texts.Get("export.warning"), Accept = Texts.Get("export.choose") };
        if (await this.workspace.Dialogs.AskAsync(warning, CancellationToken.None))
        {
            await (this.IsPhone ? this.ExportFileAsync() : this.ExportFolderAsync());
        }
    }

    private async Task ExportFolderAsync()
    {
        if (await this.workspace.Folders.ChooseAsync(Texts.Get("export.title")) is not { } folder)
        {
            return;
        }

        var target = Path.Combine(folder, this.ExportName);
        var open = this.workspace.Open;
        if (await this.workspace.Activity.RunAsync("export.busy", cancellation => MarkdownExport.WriteFolderAsync(target, open.Notebook.All, open.Cards.All, open.Versions.All, cancellation)))
        {
            this.workspace.Activity.Tell(Texts.Format("export.done", target));
            this.workspace.Platform.ShowFolder(target);
        }
    }

    private async Task ExportFileAsync()
    {
        var name = $"{this.ExportName}.zip";
        if (await this.workspace.Folders.CreateFileAsync(Texts.Get("export.title"), name) is not { } file)
        {
            return;
        }

        await using (file)
        {
            var open = this.workspace.Open;
            if (!await this.workspace.Activity.RunAsync("export.busy", cancellation => MarkdownExport.WriteZipAsync(file, open.Notebook.All, open.Cards.All, open.Versions.All, cancellation)))
            {
                return;
            }
        }

        this.workspace.Activity.Tell(Texts.Format("export.done", name));
    }

    private async Task RemindAsync(TimeOnly? time)
    {
        var reminder = this.workspace.Platform.Reminder;
        if (await this.workspace.Activity.RunAsync("reminder.busy", _ => time is { } moment ? reminder.TurnOnAsync(moment) : reminder.TurnOffAsync()))
        {
            this.workspace.Settings.Change(settings => settings with { ReminderTime = time });
        }
        else
        {
            this.Reminder = this.Reminders.First(option => option.Value == this.workspace.Settings.Current.ReminderTime);
        }
    }

    private void Change(Func<AppSettings, AppSettings> change)
    {
        if (change(this.workspace.Settings.Current) != this.workspace.Settings.Current)
        {
            this.workspace.Settings.Change(change);
        }
    }

    private void ShowModels(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName != nameof(ModelDesk.Percent))
        {
            this.OnPropertyChanged(nameof(this.ModelStatus));
            this.OnPropertyChanged(nameof(this.HasModels));
            this.OnPropertyChanged(nameof(this.NeedsSetUp));
            this.OnPropertyChanged(nameof(this.Download));
            this.OnPropertyChanged(nameof(this.HasService));
            this.OnPropertyChanged(nameof(this.ServiceStatus));
        }
    }
}
