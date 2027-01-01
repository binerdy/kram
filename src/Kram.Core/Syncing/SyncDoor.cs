using Kram.Core.Foundation.Tunnels;

namespace Kram.Core.Syncing;

// The side that shows the code of "sync now". The door stays open until this is disposed.
public sealed class SyncDoor : IShownCode
{
    private readonly SyncHub hub;
    private readonly TunnelDoor door;

    internal SyncDoor(SyncHub hub)
    {
        this.hub = hub;
        this.door = new TunnelDoor((stream, _) => hub.ReceiveAsync(stream));
    }

    public string Code => new SyncCode(this.hub.WayHere(this.door.Host), this.hub.MyId).Print();

    internal int TunnelPort => this.door.Port;

    public Task OpenTunnelAsync(TunnelProgram program, HttpClient http, CancellationToken cancellation) => this.door.OpenAsync(program, http, TimeProvider.System, cancellation);

    public void Dispose() => this.door.Dispose();
}
