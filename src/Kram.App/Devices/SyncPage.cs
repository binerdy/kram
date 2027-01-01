using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Syncing;

namespace Kram.App.Devices;

// One device shows a code, the other one scans it, and both stay the same until the page is closed.
public sealed partial class SyncPage : CodePage
{
    private CancellationTokenSource? visiting;
    private string visited = string.Empty;
    private bool? isReached;
    private List<LinkedDevice> connected = [];

    public SyncPage(Workspace workspace)
        : base(workspace)
    {
        workspace.Sync.Start();
        workspace.Sync.Changed += this.ShowState;
        workspace.Open.Changed += this.ShowState;
    }

    public override string Title => Texts.Get("sync.title");

    public override string Status => (this.IsConnected, this.visiting, this.isReached) switch
    {
        (true, _, _) => Texts.Format("sync.connected", string.Join(", ", this.connected.Select(device => device.Name))),
        (_, not null, false) => Texts.Get("sync.unreachable"),
        (_, not null, _) => Texts.Get("sync.searching"),
        _ when this.Reach == CodeReach.Nowhere => Texts.Get("sync.waiting"),
        _ => Texts.Get($"code.{this.ReachText}"),
    };

    public override string Detail => (this.IsConnected, this.visiting, this.Reach) switch
    {
        (true, _, _) => this.DescribeProgress(),
        (_, not null, _) => Texts.Get("sync.searchingHelp"),
        (_, _, CodeReach.Nowhere) => Texts.Get("sync.scanHelp"),
        _ => $"{Texts.Get($"code.{this.ReachText}Help")} {Texts.Get("sync.showHelp")}",
    };

    public bool IsConnected => this.connected.Count > 0;

    public bool CanScan => this.Workspace.Platform.CanScanCodes;

    public bool CanChooseCode => this.Comparison is null && !(this.IsConnected && this.visiting is not null);

    public bool CanShowCode => this.Reach == CodeReach.Nowhere && this.visiting is null;

    // Where both changed the same place, the person decides right here, so that the connection stays.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasComparison))]
    public partial Comparison? Comparison { get; private set; }

    public bool HasComparison => this.Comparison is not null;

    public Task StartAsync() => this.CanScan ? this.ScanAsync() : this.ShowCodeAsync();

    public override void Refresh() => this.ShowState(this, EventArgs.Empty);

    protected override void Dispose(bool disposing)
    {
        this.Workspace.Sync.Changed -= this.ShowState;
        this.Workspace.Open.Changed -= this.ShowState;
        this.StopVisiting();
        base.Dispose(disposing);
    }

    [RelayCommand]
    private Task ShowCodeAsync()
    {
        this.StopVisiting();
        return this.ShowAsync(this.Workspace.Sync.Start().OpenDoor());
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        if (await CodeEntry.ScanAsync(this.Workspace) is { } code)
        {
            await this.VisitAsync(code);
        }
    }

    [RelayCommand]
    private async Task EnterCodeAsync()
    {
        if (await CodeEntry.TypeAsync(this.Workspace, Texts.Get("sync.enterHelp"), this.Left) is { } code)
        {
            await this.VisitAsync(code);
        }
    }

    private async Task VisitAsync(string code)
    {
        if (this.Left.IsCancellationRequested)
        {
            return;
        }

        SyncVisit visit;
        try
        {
            visit = this.Workspace.Sync.Start().Visit(code);
        }
        catch (SyncException exception)
        {
            this.Workspace.Activity.Warn(Activity.Explain(exception)!);
            return;
        }

        this.TakeBack();
        this.StopVisiting();
        this.visited = visit.Device;
        this.visiting = CancellationTokenSource.CreateLinkedTokenSource(this.Left);
        this.Refresh();
        var stop = this.visiting.Token;
        await TunnelDesk.TryAsync(() => visit.StayAsync(wasReached => Dispatcher.UIThread.Post(() => this.NoteVisit(wasReached, stop)), stop));
    }

    private void StopVisiting()
    {
        this.visiting?.Cancel();
        this.visiting?.Dispose();
        this.visiting = null;
        this.visited = string.Empty;
        this.isReached = null;
    }

    private void NoteVisit(bool wasReached, CancellationToken stop)
    {
        if (!stop.IsCancellationRequested)
        {
            this.isReached = wasReached;
            this.Refresh();
        }
    }

    private void ShowState(object? sender, EventArgs e)
    {
        if (this.Left.IsCancellationRequested)
        {
            return;
        }

        this.connected = [.. this.Workspace.Open.Devices.All.Where(device => this.Workspace.Sync.IsNearby(device.Id) || (this.isReached == true && device.Id == this.visited))];
        if (this.Comparison?.IsCurrent != true)
        {
            this.Comparison = this.Workspace.Open.ToDecide is [var first, ..] ? new Comparison(this.Workspace, first, _ => this.Refresh()) : null;
        }

        this.OnPropertyChanged(nameof(this.IsConnected));
        this.OnPropertyChanged(nameof(this.CanChooseCode));
        this.OnPropertyChanged(nameof(this.CanShowCode));
        this.OnPropertyChanged(nameof(this.Status));
        this.OnPropertyChanged(nameof(this.Detail));
    }

    private string DescribeProgress()
    {
        if (this.Comparison is not null)
        {
            return Texts.Get("sync.decide");
        }

        return Texts.Get(this.connected.TrueForAll(device => this.Workspace.Sync.IsUpToDate(device.Id)) ? "sync.same" : "sync.running");
    }
}
