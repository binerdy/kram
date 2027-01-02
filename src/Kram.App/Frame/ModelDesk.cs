using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.Core.Models;

namespace Kram.App.Frame;

// The AI on this computer and the one of a service. Kram works without both, only with fewer suggestions.
public sealed partial class ModelDesk(LlamaCpp llama, HttpClient http, Activity activity, TimeProvider time) : ObservableObject, IDisposable
{
    private Action? stopSettingUp;
    private ServiceFile? services;

    public LlamaCpp Llama => llama;

    public LocalModel? Writer => llama.Folder.Writer;

    public ModelService? Service => this.services?.Current;

    // Whoever drafts and suggests at the moment.
    public IModelWriter Assistant { get; private set; } = llama;

    public bool CanWrite => this.Service is not null || this.Writer is not null;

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

    // The service is kept encrypted with the notes, so it is known only while they are open.
    public void Open(ServiceFile file)
    {
        this.services = file;
        this.ChooseAssistant();
    }

    public async Task ConnectAsync(ModelService service, CancellationToken cancellation)
    {
        await new OnlineWriter(http, service).CheckAsync(cancellation);
        this.services!.Keep(service);
        this.ChooseAssistant();
    }

    public void Disconnect()
    {
        this.services!.Forget();
        this.ChooseAssistant();
    }

    [RelayCommand]
    public void Cancel() => this.stopSettingUp?.Invoke();

    public void Dispose()
    {
        this.stopSettingUp?.Invoke();
        llama.Dispose();
    }

    private static void Report(IProgress<int> shown, double done) => shown.Report((int)(done * 100));

    private void ChooseAssistant()
    {
        this.Assistant = this.Service is { } service
            ? new FallbackWriter(new OnlineWriter(http, service), llama, new Progress<ModelException>(this.TellWhoTookOver), time)
            : llama;
        this.OnPropertyChanged(nameof(this.Service));
    }

    private void TellWhoTookOver(ModelException problem) => activity.Tell($"{Activity.Explain(problem)} {Texts.Get("service.tookOver")}");
}
