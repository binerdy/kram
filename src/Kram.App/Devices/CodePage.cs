using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Foundation.Tunnels;
using Kram.Core.Syncing;

namespace Kram.App.Devices;

// Shows a code for the camera of another device. While the way through the internet opens, the code waits:
// scanned too early, it would lead nowhere from another network.
public abstract partial class CodePage : Page, IDisposable
{
    private readonly CancellationTokenSource leaving = new();
    private IShownCode? shown;

    protected CodePage(Workspace workspace)
    {
        this.Workspace = workspace;
        this.Left = this.leaving.Token;
        this.Estimate = new OpeningEstimate(workspace.Time);
    }

    public Workspace Workspace { get; }

    public OpeningEstimate Estimate { get; }

    public abstract string Status { get; }

    public abstract string Detail { get; }

    [ObservableProperty]
    public partial string Code { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsCode), nameof(IsOpening), nameof(IsHeldBack), nameof(CanOpenTunnel), nameof(Status), nameof(Detail))]
    public partial CodeReach Reach { get; private set; }

    public bool ShowsCode => this.Reach != CodeReach.Nowhere && !this.IsHeldBack;

    public bool IsOpening => this.Reach == CodeReach.Opening;

    public bool IsHeldBack => this.IsOpening && !this.IsEarly;

    public bool CanOpenTunnel => this.Reach == CodeReach.Near && TunnelDesk.IsPossibleHere;

    protected CancellationToken Left { get; }

    protected string ReachText => this.IsOpening && this.IsEarly ? "Early" : $"{this.Reach}";

    // The person knows that both devices are in the same network and does not want to wait.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsCode), nameof(IsHeldBack), nameof(Status), nameof(Detail))]
    private partial bool IsEarly { get; set; }

    public override void Leave() => this.Dispose();

    public void NoteCopied() => this.Workspace.Activity.Tell(Texts.Get("code.copied"));

    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing && !this.Left.IsCancellationRequested)
        {
            this.leaving.Cancel();
            this.leaving.Dispose();
            this.Estimate.Stop();
            this.shown?.Dispose();
        }
    }

    protected async Task ShowAsync(IShownCode code)
    {
        this.TakeBack();
        this.shown = code;
        this.Code = code.Code;
        this.IsEarly = false;
        this.Reach = CodeReach.Near;
        if (await this.Workspace.Tunnels.FindAsync(this.Left) is { } program)
        {
            await this.OpenTunnelAsync(program);
        }
    }

    protected bool IsShown(IShownCode code) => this.shown == code && !this.Left.IsCancellationRequested;

    // Nobody can scan the code any more, but whoever did stays connected.
    protected void Hide()
    {
        this.Reach = CodeReach.Nowhere;
        this.Code = string.Empty;
    }

    protected void TakeBack()
    {
        this.Hide();
        this.shown?.Dispose();
        this.shown = null;
    }

    [RelayCommand]
    private void ShowEarly() => this.IsEarly = true;

    [RelayCommand]
    private async Task UseInternetAsync()
    {
        if (await this.Workspace.Tunnels.PrepareAsync(this.Left) is { } program)
        {
            await this.OpenTunnelAsync(program);
        }
    }

    partial void OnReachChanged(CodeReach value)
    {
        if (value == CodeReach.Opening)
        {
            this.Estimate.Start();
        }
        else
        {
            this.Estimate.Stop();
        }
    }

    private async Task OpenTunnelAsync(TunnelProgram program)
    {
        if (this.shown is not { } code || this.Reach != CodeReach.Near || this.Left.IsCancellationRequested)
        {
            return;
        }

        this.Reach = CodeReach.Opening;
        var isOpen = await TunnelDesk.TryAsync(() => code.OpenTunnelAsync(program, this.Workspace.Tunnels.Http, this.Left));
        if (this.IsShown(code) && this.IsOpening)
        {
            this.Code = code.Code;
            this.Reach = isOpen ? CodeReach.Anywhere : CodeReach.Near;
            if (!isOpen)
            {
                this.Workspace.Activity.Warn(Texts.Get("tunnel.failed"));
            }
        }
    }
}
