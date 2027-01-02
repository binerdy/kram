using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.Core.Models;
using Kram.Core.Opening;
using Kram.Core.Syncing;
using Kram.Core.Updates;

namespace Kram.App.Foundation;

// Runs work the user has to wait for and tells in plain words how it went.
public sealed partial class Activity : ObservableObject
{
    private static readonly TimeSpan NoticeTime = TimeSpan.FromSeconds(5);

    private CancellationTokenSource? current;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    public partial string Busy { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string Notice { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    public bool IsBusy => this.Busy.Length > 0;

    public bool HasNotice => this.Notice.Length > 0;

    public async Task<bool> RunAsync(string busyText, Func<CancellationToken, Task> work)
    {
        if (this.current is not null)
        {
            return false;
        }

        using var cancellation = new CancellationTokenSource();
        this.current = cancellation;
        this.Busy = Texts.Get(busyText);
        this.Notice = string.Empty;
        try
        {
            await work(cancellation.Token);
            return true;
        }
        catch (Exception exception) when (Explain(exception) is { } text)
        {
            if (text.Length > 0)
            {
                _ = this.TellAsync(text, isProblem: true);
            }

            return false;
        }
        finally
        {
            this.current = null;
            this.Busy = string.Empty;
        }
    }

    public void Tell(string text) => _ = this.TellAsync(text, isProblem: false);

    public void Warn(string text) => _ = this.TellAsync(text, isProblem: true);

    [RelayCommand]
    public void Cancel() => this.current?.Cancel();

    [RelayCommand]
    public void CloseNotice() => this.Notice = string.Empty;

    // Empty means the user changed their mind; null means a bug that must not be hidden.
    internal static string? Explain(Exception exception) => exception switch
    {
        OpeningException { Problem: OpeningProblem.Refused } or OperationCanceledException => string.Empty,
        OpeningException { Problem: OpeningProblem.Failed } failed => Texts.Format("opening.Failed", failed.Message),
        OpeningException problem => Texts.Get($"opening.{problem.Problem}"),
        ModelException { Problem: ModelProblem.Failed } => Texts.Format("problem.model", exception.Message),
        ModelException problem => Texts.Get($"models.{problem.Problem}"),
        SyncException problem => Texts.Get($"sync.{problem.Problem}"),
        UpdateException => Texts.Get("problem.update"),
        HttpRequestException => Texts.Get("problem.internet"),
        IOException or UnauthorizedAccessException or CryptographicException or InvalidOperationException => Texts.Format("problem.other", exception.Message),
        _ => null,
    };

    private async Task TellAsync(string text, bool isProblem)
    {
        this.IsProblem = isProblem;
        this.Notice = text;
        await Task.Delay(isProblem ? NoticeTime * 2 : NoticeTime, CancellationToken.None);
        if (this.Notice == text)
        {
            this.Notice = string.Empty;
        }
    }
}
