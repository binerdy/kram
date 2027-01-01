using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Kram.Core.Foundation.Networking;

internal static class LocalNetwork
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    public static IReadOnlyList<string> Addresses => [.. Places.Select(place => place.Address.ToString())];

    public static IReadOnlyList<IPAddress> Broadcasts => [.. Places.Select(place => BroadcastOf(place.Address, place.IPv4Mask)).Distinct()];

    private static IReadOnlyList<UnicastIPAddressInformation> Places =>
        [.. NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up && network.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(network => network.GetIPProperties().UnicastAddresses)
            .Where(place => place.Address.AddressFamily == AddressFamily.InterNetwork)];

    // A computer often has addresses that lead nowhere from outside, so all are tried at once.
    public static async Task<Socket?> ConnectAsync(IReadOnlyList<string> addresses, int port, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(Patience);
        var attempts = addresses.Select(address => TryAsync(address, port, timeout.Token)).ToList();
        Socket? first = null;
        await foreach (var attempt in Task.WhenEach(attempts).ConfigureAwait(false))
        {
            var socket = await attempt.ConfigureAwait(false);
            if (first is not null)
            {
                socket?.Dispose();
            }
            else if (socket is not null)
            {
                first = socket;
                await timeout.CancelAsync().ConfigureAwait(false);
            }
        }

        return first;
    }

    private static async Task<Socket?> TryAsync(string address, int port, CancellationToken cancellation)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(address, port, cancellation).ConfigureAwait(false);
            return socket;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException or ArgumentException)
        {
            socket.Dispose();
            return null;
        }
    }

    private static IPAddress BroadcastOf(IPAddress address, IPAddress mask) =>
        new([.. address.GetAddressBytes().Zip(mask.GetAddressBytes(), (part, network) => (byte)(part | ~network))]);
}
