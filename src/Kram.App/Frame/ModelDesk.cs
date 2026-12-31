using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Settings;
using Kram.Core.Models;

namespace Kram.App.Frame;

// Knows which models on this computer can help. Kram works without any, only with fewer suggestions.
public sealed partial class ModelDesk(Ollama ollama, SettingsFile settings) : ObservableObject
{
    public Ollama Ollama => ollama;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Writer), nameof(Comparer), nameof(CanWrite))]
    public partial IReadOnlyList<LocalModel> All { get; private set; } = [];

    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    public string? Writer => Pick(this.All.Where(model => model.Writes), settings.Current.WritingModel);

    public string? Comparer => Pick(this.All.Where(model => model.Compares), settings.Current.ComparingModel);

    public bool CanWrite => this.Writer is not null;

    public async Task LookAsync()
    {
        try
        {
            this.All = await ollama.ListAsync(CancellationToken.None);
            this.IsRunning = true;
        }
        catch (ModelException)
        {
            this.All = [];
            this.IsRunning = false;
        }
    }

    private static string? Pick(IEnumerable<LocalModel> able, string? wanted)
    {
        var names = able.Select(model => model.Name).ToList();
        return wanted is not null && names.Contains(wanted) ? wanted : names.FirstOrDefault();
    }
}
