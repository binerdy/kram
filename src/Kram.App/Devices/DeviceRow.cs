using Kram.App.Foundation;
using Kram.Core.Syncing;

namespace Kram.App.Devices;

public sealed record DeviceRow(LinkedDevice Device, bool IsNearby, bool IsUpToDate, SyncProblem? Problem)
{
    public string Name => this.Device.Name;

    public string Status => (this.Problem, this.IsNearby, this.IsUpToDate) switch
    {
        ({ } problem, _, _) => Texts.Get($"sync.{problem}"),
        (_, true, true) => Texts.Get("device.same"),
        (_, true, false) => Texts.Get("sync.running"),
        _ => Texts.Format("device.lastSync", Texts.Ago(this.Device.LastSync)),
    };
}
