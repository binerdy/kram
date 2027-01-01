using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Kram.Core.Foundation.Networking;

// AES-256-GCM with a key for each direction. The number of each message goes into the nonce, so none can be repeated or left out.
internal sealed class SecureChannel : IAsyncDisposable
{
    private const int KeySize = 32;
    private const int TagSize = 16;
    private const int NonceSize = 12;
    private const int LargestMessage = 64 * 1024 * 1024;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Wire wire;
    private readonly byte[] secret;
    private readonly AesGcm sending;
    private readonly AesGcm receiving;
    private ulong sent;
    private ulong received;

    public SecureChannel(Wire wire, byte[] secret, bool isCaller)
    {
        this.wire = wire;
        this.secret = secret;
        this.sending = new AesGcm(this.Derive(isCaller ? "caller" : "answerer"), TagSize);
        this.receiving = new AesGcm(this.Derive(isCaller ? "answerer" : "caller"), TagSize);
    }

    // A secret that only the two ends of this channel know.
    public byte[] Derive(string purpose) => HKDF.DeriveKey(HashAlgorithmName.SHA256, this.secret, KeySize, [], Encoding.UTF8.GetBytes($"Kram channel {purpose}"));

    public Task SendAsync<T>(T message, CancellationToken cancellation)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(message, JsonSerializerOptions.Web);
        var box = new byte[content.Length + TagSize];
        this.sending.Encrypt(NonceOf(this.sent++), content, box.AsSpan(0, content.Length), box.AsSpan(content.Length));
        return this.wire.WriteAsync(box, cancellation);
    }

    public Task<T> ReceiveAsync<T>(CancellationToken cancellation) => this.ReceiveAsync<T>(Patience, cancellation);

    // Throws CryptographicException if the other side does not know the secret or somebody changed something on the way.
    public async Task<T> ReceiveAsync<T>(TimeSpan patience, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(patience);
        var box = await this.wire.ReadAsync(LargestMessage, timeout.Token).ConfigureAwait(false);
        if (box.Length < TagSize)
        {
            throw new InvalidDataException("The message is too short.");
        }

        var content = new byte[box.Length - TagSize];
        this.receiving.Decrypt(NonceOf(this.received++), box.AsSpan(0, content.Length), box.AsSpan(content.Length), content);
        return JsonSerializer.Deserialize<T>(content, JsonSerializerOptions.Web) ?? throw new InvalidDataException("The message is empty.");
    }

    public async ValueTask DisposeAsync()
    {
        this.sending.Dispose();
        this.receiving.Dispose();
        CryptographicOperations.ZeroMemory(this.secret);
        await this.wire.DisposeAsync().ConfigureAwait(false);
    }

    private static byte[] NonceOf(ulong number)
    {
        var nonce = new byte[NonceSize];
        BinaryPrimitives.WriteUInt64BigEndian(nonce.AsSpan(NonceSize - sizeof(ulong)), number);
        return nonce;
    }
}
