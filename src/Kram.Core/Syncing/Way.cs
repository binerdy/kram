using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Kram.Core.Foundation.Networking;
using Kram.Core.Foundation.Tunnels;

namespace Kram.Core.Syncing;

// Where a device can be called: directly in the same network, or through a tunnel from anywhere.
internal sealed record Way(IReadOnlyList<string> Addresses, int Port, string Tunnel = "")
{
    private static readonly TimeSpan HandshakeTime = TimeSpan.FromSeconds(15);

    public static Way? Read(string addresses, string port)
    {
        var places = addresses.Split('+', StringSplitOptions.RemoveEmptyEntries).ToLookup(QuickTunnel.IsHost);
        return ushort.TryParse(port, CultureInfo.InvariantCulture, out var number) ? new Way([.. places[false]], number, places[true].FirstOrDefault(string.Empty)) : null;
    }

    public static string AddressOf(Socket socket) => ((IPEndPoint)socket.RemoteEndPoint!).Address.MapToIPv4().ToString();

    public string Print()
    {
        var places = this.Tunnel.Length > 0 ? this.Addresses.Append(this.Tunnel.ToUpperInvariant()) : this.Addresses;
        return string.Create(CultureInfo.InvariantCulture, $"{string.Join('+', places)}/{this.Port}");
    }

    // The address is empty if the call went through the tunnel.
    public async Task<(SecureChannel Channel, string Address)> CallAsync(byte[] secret, CancellationToken cancellation)
    {
        try
        {
            if (await this.CallDirectlyAsync(secret, cancellation).ConfigureAwait(false) is { } direct)
            {
                return direct;
            }

            if (this.Tunnel.Length > 0)
            {
                var stream = await WebSocketDoor.KnockAsync(WebSocketDoor.AddressOf(this.Tunnel), cancellation).ConfigureAwait(false);
                return (await GreetAsync(stream, secret, cancellation).ConfigureAwait(false), string.Empty);
            }
        }
        catch (Exception exception) when (Trouble.IsExpected(exception) && !cancellation.IsCancellationRequested)
        {
            throw new SyncException(SyncProblem.NotReachable, exception);
        }

        throw new SyncException(SyncProblem.NotReachable);
    }

    private static async Task<SecureChannel> GreetAsync(Stream stream, byte[] secret, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(HandshakeTime);
        try
        {
            return await Handshake.CallAsync(stream, secret, timeout.Token).ConfigureAwait(false);
        }
        catch
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    // In a foreign network somebody else may live at the same address. That one does not know the secret.
    private async Task<(SecureChannel Channel, string Address)?> CallDirectlyAsync(byte[] secret, CancellationToken cancellation)
    {
        try
        {
            return await LocalNetwork.ConnectAsync(this.Addresses, this.Port, cancellation).ConfigureAwait(false) is { } socket
                ? (await GreetAsync(new NetworkStream(socket, ownsSocket: true), secret, cancellation).ConfigureAwait(false), AddressOf(socket))
                : null;
        }
        catch (Exception exception) when (Trouble.IsExpected(exception) && !cancellation.IsCancellationRequested)
        {
            return null;
        }
    }
}
