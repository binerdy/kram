using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Kram.App.Foundation;

public sealed partial class Question : ObservableObject
{
    private readonly TaskCompletionSource<bool> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public required string Title { get; init; }

    public string Message { get; init; } = string.Empty;

    public string Accept { get; init; } = Texts.Get("ok");

    public string Refuse { get; init; } = Texts.Get("cancel");

    public bool IsDestructive { get; init; }

    // Empty if a yes or no is enough.
    public string InputLabel { get; init; } = string.Empty;

    public bool HasInput => this.InputLabel.Length > 0;

    [ObservableProperty]
    public partial string Input { get; set; } = string.Empty;

    internal Task<bool> Answer => this.answer.Task;

    [RelayCommand]
    public void Yes() => this.answer.TrySetResult(true);

    [RelayCommand]
    public void No() => this.answer.TrySetResult(false);
}
