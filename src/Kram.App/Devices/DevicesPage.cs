using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;

namespace Kram.App.Devices;

public sealed partial class DevicesPage(Workspace workspace) : Page
{
    public override string Title => Texts.Get("devices.title");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLinked), nameof(CanScanFirst))]
    public partial IReadOnlyList<DeviceRow> Devices { get; private set; } = [];

    public bool IsLinked => this.Devices.Count > 0;

    public bool CanScan => workspace.Platform.CanScanCodes;

    public bool CanScanFirst => this.CanScan && !this.IsLinked;

    public bool CanUseTunnels => TunnelDesk.IsPossibleHere;

    public TunnelDesk Tunnels => workspace.Tunnels;

    public override void Refresh()
    {
        workspace.Sync.Changed += this.List;
        this.List(this, EventArgs.Empty);
        _ = this.Tunnels.FindAsync(CancellationToken.None);
    }

    public override void Leave() => workspace.Sync.Changed -= this.List;

    [RelayCommand]
    private async Task SyncNowAsync()
    {
        await workspace.Platform.AllowNetworkAsync();
        var page = new SyncPage(workspace);
        workspace.Navigator.Go(page);
        await page.StartAsync();
    }

    [RelayCommand]
    private async Task ShowCodeAsync()
    {
        await workspace.Platform.AllowNetworkAsync();
        var page = new LinkPage(workspace);
        workspace.Navigator.Go(page);
        await page.ShowCodeAsync();
    }

    [RelayCommand]
    private async Task ScanCodeAsync()
    {
        await workspace.Platform.AllowNetworkAsync();
        if (await CodeEntry.ScanAsync(workspace) is { } code)
        {
            await this.LinkAsync(code);
        }
    }

    [RelayCommand]
    private async Task EnterCodeAsync()
    {
        await workspace.Platform.AllowNetworkAsync();
        if (await CodeEntry.TypeAsync(workspace, Texts.Get("linking.enterHelp"), CancellationToken.None) is { } code)
        {
            await this.LinkAsync(code);
        }
    }

    [RelayCommand]
    private async Task RemoveAsync(DeviceRow row)
    {
        var question = new Question { Title = Texts.Format("device.remove", row.Name), Message = Texts.Get("device.removeHelp"), Accept = Texts.Get("remove"), IsDestructive = true };
        if (await workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            workspace.Open.Devices.Remove(row.Device.Id);
            this.List(this, EventArgs.Empty);
        }
    }

    private Task LinkAsync(string code) => workspace.Activity.RunAsync("linking.busy", async cancellation =>
    {
        var device = await workspace.Sync.Start().LinkAsync(code, cancellation);
        this.List(this, EventArgs.Empty);
        workspace.Activity.Tell(Texts.Format("linking.Linked", device.Name));
    });

    private void List(object? sender, EventArgs e) =>
        this.Devices = [.. workspace.Open.Devices.All.Select(device => new DeviceRow(device, workspace.Sync.IsNearby(device.Id), workspace.Sync.IsUpToDate(device.Id), workspace.Sync.ProblemWith(device.Id)))];
}
