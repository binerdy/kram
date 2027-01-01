using System.Text;
using Kram.Core.Foundation.Tunnels;

namespace Kram.Core.Syncing;

// One new device may use the code, once, for a few minutes, and only after the person agreed.
public sealed class Invitation : IShownCode
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LongestOpening = TimeSpan.FromMinutes(12);

    private readonly SyncHub hub;
    private readonly TunnelDoor door;
    private readonly string secret = LinkCode.CreateSecret();
    private readonly TaskCompletionSource<LinkedDevice> linked = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource ending;
    private volatile bool isOver;

    internal Invitation(SyncHub hub, Func<string, Task<bool>> confirm, TimeProvider time)
    {
        this.hub = hub;
        this.Confirm = confirm;
        this.door = new TunnelDoor((stream, _) => hub.ReceiveAsync(stream));
        this.ending = new CancellationTokenSource(Lifetime, time);
        this.ending.Token.Register(this.Close);
    }

    public string Code => new LinkCode(this.hub.WayHere(this.door.Host), this.secret).Print();

    // Cancelled when the time is over.
    public Task<LinkedDevice> Linked => this.linked.Task;

    internal ReadOnlyMemory<byte> Secret => Encoding.ASCII.GetBytes(this.secret);

    internal Func<string, Task<bool>> Confirm { get; }

    internal int TunnelPort => this.door.Port;

    // The time starts anew once the code works everywhere.
    public async Task OpenTunnelAsync(TunnelProgram program, HttpClient http, CancellationToken cancellation)
    {
        this.EndAfter(LongestOpening);
        try
        {
            await this.door.OpenAsync(program, http, TimeProvider.System, cancellation).ConfigureAwait(false);
        }
        finally
        {
            this.EndAfter(Lifetime);
        }
    }

    public void Dispose()
    {
        this.Close();
        this.door.Dispose();
        this.ending.Dispose();
    }

    // Somebody has used the code. From now on it only depends on the two people.
    internal void Accept()
    {
        this.EndAfter(Timeout.InfiniteTimeSpan);
        this.isOver = true;
    }

    internal void Complete(LinkedDevice device) => this.linked.TrySetResult(device);

    internal void Fail(Exception reason) => this.linked.TrySetException(reason);

    private void EndAfter(TimeSpan time)
    {
        if (!this.isOver)
        {
            this.ending.CancelAfter(time);
        }
    }

    private void Close()
    {
        this.isOver = true;
        this.hub.Close(this);
        this.linked.TrySetCanceled(CancellationToken.None);
    }
}
