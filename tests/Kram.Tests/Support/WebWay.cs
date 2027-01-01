using System.Net;
using System.Net.Sockets;
using Kram.Core.Foundation.Tunnels;

namespace Kram.Tests.Support;

// Stands in for Cloudflare: whatever arrives here goes on inside a web connection.
internal sealed class WebWay : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public WebWay(int door)
    {
        this.listener.Start();
        _ = this.PassOnAsync(new Uri($"ws://127.0.0.1:{door}/sync", UriKind.Absolute));
    }

    public int Port => ((IPEndPoint)this.listener.LocalEndpoint).Port;

    public void Dispose() => this.listener.Dispose();

    private async Task PassOnAsync(Uri door)
    {
        using var client = await this.listener.AcceptTcpClientAsync();
        await using var web = await WebSocketDoor.KnockAsync(door, CancellationToken.None);
        await Task.WhenAny(client.GetStream().CopyToAsync(web), web.CopyToAsync(client.GetStream()));
    }
}
