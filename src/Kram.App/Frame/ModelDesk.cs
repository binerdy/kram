using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.Core.Models;

namespace Kram.App.Frame;

// The AI on this computer. Kram works without it, only with fewer suggestions.
public sealed partial class ModelDesk(LlamaCpp llama, Activity activity) : ObservableObject, IDisposable
{
    private Action? stopSettingUp;

    public LlamaCpp Llama => llama;

    public LocalModel? Writer => llama.Folder.Writer;

    public bool CanWrite => this.Writer is not null;

    public bool CanCompare => llama.Folder.Comparer is not null;

    [ObservableProperty]
    public partial bool IsSettingUp { get; private set; }

    [ObservableProperty]
    public partial int Percent { get; private set; }

    // Goes on while the person looks at other pages, because several gigabytes take their time.
    public async Task SetUpAsync(LocalModel writer)
    {
        if (this.IsSettingUp)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        this.stopSettingUp = cancellation.Cancel;
        this.Percent = 0;
        this.IsSettingUp = true;
        try
        {
            var shown = new Progress<int>(percent => this.Percent = percent);
            await Task.Run(() => llama.SetUpAsync(writer, done => Report(shown, done), cancellation.Token), cancellation.Token);
            activity.Tell(Texts.Get("models.done"));
        }
        catch (Exception exception) when (Activity.Explain(exception) is { } text)
        {
            if (text.Length > 0)
            {
                activity.Warn(text);
            }
        }
        finally
        {
            this.stopSettingUp = null;
            this.IsSettingUp = false;
        }
    }

    [RelayCommand]
    public void Cancel() => this.stopSettingUp?.Invoke();

    public void Dispose()
    {
        this.stopSettingUp?.Invoke();
        llama.Dispose();
    }

    private static void Report(IProgress<int> shown, double done) => shown.Report((int)(done * 100));
}
