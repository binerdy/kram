using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Syncing;

namespace Kram.App.Devices;

public sealed partial class LinkPage(Workspace workspace) : CodePage(workspace)
{
    private string other = string.Empty;

    public override string Title => Texts.Get("linking.title");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status), nameof(Detail), nameof(CanRenew), nameof(IsLinked))]
    public partial LinkOutcome Outcome { get; private set; }

    public override string Status => this.Outcome == LinkOutcome.Waiting ? Texts.Get($"code.{this.ReachText}") : Texts.Format($"linking.{this.Outcome}", this.other);

    public override string Detail => this.Outcome == LinkOutcome.Waiting ? $"{Texts.Get($"code.{this.ReachText}Help")} {Texts.Get("linking.once")}" : Texts.Get($"linking.{this.Outcome}Help");

    public bool CanRenew => this.Outcome is LinkOutcome.Expired or LinkOutcome.Failed;

    public bool IsLinked => this.Outcome == LinkOutcome.Linked;

    [RelayCommand]
    public Task ShowCodeAsync()
    {
        this.Outcome = LinkOutcome.Waiting;
        var invitation = this.Workspace.Sync.Start().Invite(this.ConfirmAsync);
        return Task.WhenAll(this.ShowAsync(invitation), this.WaitAsync(invitation));
    }

    [RelayCommand]
    private void Finish() => this.Workspace.Navigator.Back();

    private async Task WaitAsync(Invitation invitation)
    {
        var outcome = LinkOutcome.Linked;
        try
        {
            this.other = (await invitation.Linked).Name;
        }
        catch (OperationCanceledException)
        {
            outcome = LinkOutcome.Expired;
        }
        catch (Exception exception) when (Activity.Explain(exception) is not null)
        {
            outcome = LinkOutcome.Failed;
        }

        if (this.IsShown(invitation))
        {
            this.Hide();
            this.Outcome = outcome;
        }
    }

    private Task<bool> ConfirmAsync(string name) => Dispatcher.UIThread.InvokeAsync(async () =>
    {
        this.Hide();
        this.other = name;
        this.Outcome = LinkOutcome.Copying;
        var question = new Question { Title = Texts.Format("linking.ask", name), Message = Texts.Get("linking.askHelp"), Accept = Texts.Get("linking.yes") };
        return await this.Workspace.Dialogs.AskAsync(question, this.Left);
    });
}
