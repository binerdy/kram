using Kram.Core.Foundation.Networking;

namespace Kram.Core.Syncing;

// The side that scanned the code of "sync now". It stays with the way that worked.
public sealed class SyncVisit
{
    private static readonly TimeSpan LongestRound = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan Glance = TimeSpan.FromMilliseconds(250);

    private readonly SyncHub hub;
    private readonly Way way;
    private bool usesTunnel;

    internal SyncVisit(SyncHub hub, string device, Way way)
    {
        this.hub = hub;
        this.Device = device;
        this.way = way;
    }

    public string Device { get; }

    // Syncs until it is cancelled: at once after a change here, and every few seconds to fetch changes from there.
    public async Task StayAsync(Action<bool> tellWhetherReached, CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            var isReached = await this.TrySyncAsync(cancellation).ConfigureAwait(false);
            tellWhetherReached(isReached);
            var waited = TimeSpan.Zero;
            do
            {
                await Task.Delay(Glance, cancellation).ConfigureAwait(false);
                waited += Glance;
            }
            while (waited < Pause && (!isReached || this.hub.IsUpToDate(this.Device)));
        }
    }

    private async Task<bool> TrySyncAsync(CancellationToken cancellation)
    {
        using var round = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        round.CancelAfter(LongestRound);
        try
        {
            var chosen = this.usesTunnel ? this.way with { Addresses = [] } : this.way;
            this.usesTunnel = !await this.hub.SyncAsync(this.Device, chosen, round.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when ((Trouble.IsExpected(exception) || exception is SyncException) && !cancellation.IsCancellationRequested)
        {
            this.usesTunnel = false;
            return false;
        }
    }
}
