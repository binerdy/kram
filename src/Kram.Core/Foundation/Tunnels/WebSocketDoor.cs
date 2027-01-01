using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Kram.Core.Foundation.Tunnels;

// The tunnel carries only web traffic, so our encrypted connection travels inside a WebSocket (RFC 6455).
internal static class WebSocketDoor
{
    private const string Path = "/sync";

    private const int LongestRequest = 8 * 1024;
    private const string HandshakeId = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(20);

    public static Uri AddressOf(string host) => new($"wss://{host}{Path}", UriKind.Absolute);

    public static async Task<Stream> KnockAsync(Uri address, CancellationToken cancellation)
    {
        var socket = new ClientWebSocket();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(ConnectTimeout);
        try
        {
            await socket.ConnectAsync(address, timeout.Token).ConfigureAwait(false);
            return WebSocketStream.Create(socket, WebSocketMessageType.Binary, ownsWebSocket: true);
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException)
        {
            socket.Dispose();
            cancellation.ThrowIfCancellationRequested();
            throw new IOException("The tunnel does not answer.", exception);
        }
    }

    // Null for visitors that want anything else, such as a browser.
    public static async Task<Stream?> AnswerAsync(Stream connection, CancellationToken cancellation)
    {
        var lines = (await ReadRequestAsync(connection, cancellation).ConfigureAwait(false)).Split("\r\n");
        var key = lines.Skip(1)
            .Select(line => line.Split(':', 2))
            .FirstOrDefault(header => header.Length == 2 && header[0].Equals("Sec-WebSocket-Key", StringComparison.OrdinalIgnoreCase))?[1].Trim();
        if (key is null || !lines[0].StartsWith($"GET {Path} ", StringComparison.Ordinal))
        {
            await connection.WriteAsync("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), cancellation).ConfigureAwait(false);
            return null;
        }

        var answer = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {Accept(key)}\r\n\r\n";
        await connection.WriteAsync(Encoding.ASCII.GetBytes(answer), cancellation).ConfigureAwait(false);
        var socket = WebSocket.CreateFromStream(connection, new WebSocketCreationOptions { IsServer = true });
        return WebSocketStream.Create(socket, WebSocketMessageType.Binary, ownsWebSocket: true);
    }

    // Byte by byte, because whatever follows the request already belongs to the WebSocket.
    private static async Task<string> ReadRequestAsync(Stream connection, CancellationToken cancellation)
    {
        var request = new List<byte>();
        var next = new byte[1];
        while (request.Count < LongestRequest)
        {
            await connection.ReadExactlyAsync(next, cancellation).ConfigureAwait(false);
            request.Add(next[0]);
            if (CollectionsMarshal.AsSpan(request).EndsWith("\r\n\r\n"u8))
            {
                return Encoding.ASCII.GetString([.. request]);
            }
        }

        throw new InvalidDataException("The request is too long.");
    }

    // The standard asks for SHA-1 here; it protects nothing.
#pragma warning disable CA5350, RS0030, S4790
    private static string Accept(string key) => Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + HandshakeId)));
#pragma warning restore CA5350, RS0030, S4790
}
