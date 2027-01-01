using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Kram.Core.Syncing;

// "I am here", readable only by linked devices. To everyone else it is noise that looks different every time.
internal static class Beacon
{
    private const int NonceSize = 16;
    private const int TagSize = 16;
    private const int TagsPerStep = 4;
    private const int HeadSize = 5 + sizeof(ushort) + NonceSize;

    private static ReadOnlySpan<byte> Magic => "KRAMB"u8;

    public static byte[] Create(string myId, int port, IReadOnlyList<LinkedDevice> devices)
    {
        // Random tags fill it up, so the size does not tell how many devices there are.
        var beacon = RandomNumberGenerator.GetBytes(HeadSize + (((devices.Count / TagsPerStep) + 1) * TagsPerStep * TagSize));
        Magic.CopyTo(beacon);
        BinaryPrimitives.WriteUInt16BigEndian(beacon.AsSpan(Magic.Length), (ushort)port);
        for (var index = 0; index < devices.Count; index++)
        {
            TagOf(devices[index].Key, myId, beacon.AsSpan(0, HeadSize)).CopyTo(beacon.AsSpan(HeadSize + (index * TagSize)));
        }

        return beacon;
    }

    public static (LinkedDevice Device, int Port)? Recognise(byte[] beacon, IReadOnlyList<LinkedDevice> devices)
    {
        if (beacon.Length < HeadSize || !beacon.AsSpan().StartsWith(Magic))
        {
            return null;
        }

        foreach (var device in devices)
        {
            var expected = TagOf(device.Key, device.Id, beacon.AsSpan(0, HeadSize));
            for (var start = HeadSize; start + TagSize <= beacon.Length; start += TagSize)
            {
                if (CryptographicOperations.FixedTimeEquals(expected, beacon.AsSpan(start, TagSize)))
                {
                    return (device, BinaryPrimitives.ReadUInt16BigEndian(beacon.AsSpan(Magic.Length)));
                }
            }
        }

        return null;
    }

    private static byte[] TagOf(ReadOnlyMemory<byte> key, string sender, ReadOnlySpan<byte> head) =>
        HMACSHA256.HashData(key.Span, (byte[])[.. "Kram beacon"u8, .. Encoding.UTF8.GetBytes(sender), .. head])[..TagSize];
}
