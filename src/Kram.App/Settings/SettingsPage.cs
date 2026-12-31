using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Welcome;
using Kram.Core.Exporting;

namespace Kram.App.Settings;

public sealed partial class SettingsPage : Page
{
    private static readonly int[] Limits = [10, 20, 30, 50, 100];
    private static readonly int[] Hours = [7, 8, 9, 12, 17, 18, 19, 20, 21];

    private readonly Workspace workspace;
    private bool isFilling;

    public SettingsPage(Workspace workspace)
    {
        this.workspace = workspace;
        var settings = workspace.Settings.Current;
        this.Theme = this.Themes.First(option => option.Value == settings.Theme);
        this.Language = this.Languages.First(option => option.Value == settings.Language);
        this.DailyCards = this.DailyLimits.FirstOrDefault(option => option.Value == settings.DailyCards) ?? this.DailyLimits[0];
        this.Reminder = this.Reminders.FirstOrDefault(option => option.Value == settings.ReminderTime) ?? this.Reminders[0];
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

    [ObservableProperty]
    public partial IReadOnlyList<string> Writers { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<string> Comparers { get; private set; } = [];

    [ObservableProperty]
    public partial string? Writer { get; set; }

    [ObservableProperty]
    public partial string? Comparer { get; set; }

    [ObservableProperty]
    public partial string ModelStatus { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool NeedsComparer { get; private set; }

    public bool OpensWithTouch => this.workspace.Door.Passkey is not null;

    public string TouchStatus => Texts.Get(this.OpensWithTouch ? "settings.touchOn" : "settings.touchOff");

    public string DataFolder => this.workspace.Platform.DataFolder;

    public override void Refresh()
    {
        this.ShowModels();
        _ = this.LookForModelsAsync();
    }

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

    partial void OnReminderChanged(Option<TimeOnly?> value)
    {
        if (value.Value != this.workspace.Settings.Current.ReminderTime)
        {
            _ = this.RemindAsync(value.Value);
        }
    }

    partial void OnWriterChanged(string? value) => this.ChooseModel(settings => settings with { WritingModel = value });

    partial void OnComparerChanged(string? value) => this.ChooseModel(settings => settings with { ComparingModel = value });

    [RelayCommand]
    private async Task LookForModelsAsync()
    {
        await this.workspace.Models.LookAsync();
        this.ShowModels();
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
    private void ShowDataFolder() => this.workspace.Platform.ShowFolder(this.DataFolder);

    [RelayCommand]
    private async Task ExportAsync()
    {
        var warning = new Question { Title = Texts.Get("export.title"), Message = Texts.Get("export.warning"), Accept = Texts.Get("export.choose") };
        if (!await this.workspace.Dialogs.AskAsync(warning, CancellationToken.None) || await this.workspace.Folders.ChooseAsync(Texts.Get("export.title")) is not { } folder)
        {
            return;
        }

        var target = Path.Combine(folder, $"Kram {this.workspace.Open.Plan.Today:yyyy-MM-dd}");
        if (await this.workspace.Activity.RunAsync("export.busy", cancellation => MarkdownExport.WriteAsync(target, this.workspace.Open.Notebook.All, this.workspace.Open.Cards.All, cancellation)))
        {
            this.workspace.Activity.Tell(Texts.Format("export.done", target));
            this.workspace.Platform.ShowFolder(target);
        }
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

    private void ChooseModel(Func<AppSettings, AppSettings> change)
    {
        if (!this.isFilling)
        {
            this.Change(change);
        }
    }

    private void ShowModels()
    {
        var models = this.workspace.Models;
        this.isFilling = true;
        this.Writers = [.. models.All.Where(model => model.Writes).Select(model => model.Name)];
        this.Comparers = [.. models.All.Where(model => model.Compares).Select(model => model.Name)];
        this.Writer = models.Writer;
        this.Comparer = models.Comparer;
        this.isFilling = false;
        this.NeedsComparer = models.IsRunning && models.Comparer is null;
        this.ModelStatus = Texts.Get(models.IsRunning ? "models.running" : "models.missing");
    }
}
