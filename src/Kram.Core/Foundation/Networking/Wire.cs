using System.Buffers.Binary;

namespace Kram.Core.Foundation.Networking;

// Cuts a stream into messages: a length, then the content.
internal sealed class Wire(Stream stream) : IAsyncDisposable
{
    public async Task WriteAsync(ReadOnlyMemory<byte> message, CancellationToken cancellation)
    {
        var size = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(size, message.Length);
        await stream.WriteAsync(size, cancellation).ConfigureAwait(false);
        await stream.WriteAsync(message, cancellation).ConfigureAwait(false);
        await stream.FlushAsync(cancellation).ConfigureAwait(false);
    }

    public async Task<byte[]> ReadAsync(int largest, CancellationToken cancellation)
    {
        var size = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(size, cancellation).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadInt32BigEndian(size);
        if (length < 0 || length > largest)
        {
            throw new InvalidDataException("The other side sent a message of an impossible size.");
        }

        var message = new byte[length];
        await stream.ReadExactlyAsync(message, cancellation).ConfigureAwait(false);
        return message;
    }

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}
