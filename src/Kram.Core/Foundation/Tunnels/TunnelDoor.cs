using System.Net;
using System.Net.Sockets;

namespace Kram.Core.Foundation.Tunnels;

// Lets in visitors from the internet. The tunnel exists only as long as this object.
internal sealed class TunnelDoor : IDisposable
{
    private const int MostVisitors = 16;

    private static readonly TimeSpan GreetingTimeout = TimeSpan.FromSeconds(15);

    private readonly Func<Stream, CancellationToken, Task> receive;
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stopping = new();
    private QuickTunnel? tunnel;
    private int visitors;

    public TunnelDoor(Func<Stream, CancellationToken, Task> receive)
    {
        this.receive = receive;
        this.listener.Start();
        _ = this.AcceptAsync();
    }

    public string Host => this.tunnel?.Host ?? string.Empty;

    public int Port => ((IPEndPoint)this.listener.LocalEndpoint).Port;

    public async Task OpenAsync(TunnelProgram program, HttpClient http, TimeProvider time, CancellationToken cancellation)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation, this.stopping.Token);
        var opened = await QuickTunnel.OpenAsync(program.File, this.Port, stop.Token).ConfigureAwait(false);
        try
        {
            await TunnelName.WaitUntilKnownAsync(opened.Host, http, time, stop.Token).ConfigureAwait(false);
            this.tunnel = opened;
            stop.Token.ThrowIfCancellationRequested();
        }
        catch
        {
            opened.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        this.stopping.Cancel();
        this.tunnel?.Dispose();
        this.listener.Dispose();
        this.stopping.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (!this.stopping.IsCancellationRequested)
            {
                _ = this.ReceiveAsync(await this.listener.AcceptTcpClientAsync(this.stopping.Token).ConfigureAwait(false));
            }
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException or ObjectDisposedException)
        {
            // The door was closed.
        }
    }

    private async Task ReceiveAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                if (Interlocked.Increment(ref this.visitors) > MostVisitors)
                {
                    return;
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(this.stopping.Token);
                timeout.CancelAfter(GreetingTimeout);
                if (await WebSocketDoor.AnswerAsync(client.GetStream(), timeout.Token).ConfigureAwait(false) is { } stream)
                {
                    await using (stream.ConfigureAwait(false))
                    {
                        await this.receive(stream, this.stopping.Token).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or OperationCanceledException or ObjectDisposedException)
            {
                // The visitor left, spoke nonsense or was too slow.
            }
            finally
            {
                Interlocked.Decrement(ref this.visitors);
            }
        }
    }
}
