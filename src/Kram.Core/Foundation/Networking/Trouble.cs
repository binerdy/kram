using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace Kram.Core.Foundation.Networking;

internal static class Trouble
{
    // Broken off, too slow, or somebody who speaks another language. None of it is a mistake in Kram.
    public static bool IsExpected(Exception exception) =>
        exception is IOException or SocketException or UnauthorizedAccessException or CryptographicException or InvalidDataException or JsonException or OperationCanceledException or ObjectDisposedException;
}
