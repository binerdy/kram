using System.Security.Cryptography;
using System.Text;

namespace Kram.Core.Foundation.Sealing;

// AES-256-GCM. A box opens only under the label it was sealed with, so nobody can swap two boxes unnoticed.
public sealed class SealingKey : IDisposable
{
    public const int Size = 32;

    private const byte Version = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int HeadSize = 1 + NonceSize + TagSize;
    private const int DisguiseLength = 32;

    private readonly byte[] bytes;

    private SealingKey(byte[] bytes) => this.bytes = bytes;

    public static SealingKey Create() => new(RandomNumberGenerator.GetBytes(Size));

    public static SealingKey From(ReadOnlySpan<byte> secret, string purpose)
    {
        var derived = new byte[Size];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, derived, [], Encoding.UTF8.GetBytes(purpose));
        return new SealingKey(derived);
    }

    public SealingKey For(string purpose) => From(this.bytes, purpose);

    public byte[] Seal(ReadOnlySpan<byte> content, string label)
    {
        var box = new byte[HeadSize + content.Length];
        box[0] = Version;
        var nonce = box.AsSpan(1, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(this.bytes, TagSize);
        aes.Encrypt(nonce, content, box.AsSpan(HeadSize), box.AsSpan(1 + NonceSize, TagSize), Encoding.UTF8.GetBytes(label));
        return box;
    }

    // Throws CryptographicException if the key or the label is wrong or somebody changed the box.
    public byte[] Open(ReadOnlySpan<byte> box, string label)
    {
        if (box.Length < HeadSize || box[0] != Version)
        {
            throw new CryptographicException("This is not a box of this version.");
        }

        var content = new byte[box.Length - HeadSize];
        using var aes = new AesGcm(this.bytes, TagSize);
        aes.Decrypt(box.Slice(1, NonceSize), box[HeadSize..], box.Slice(1 + NonceSize, TagSize), content, Encoding.UTF8.GetBytes(label));
        return content;
    }

    public byte[] SealKey(SealingKey other, string label) => this.Seal(other.bytes, label);

    public SealingKey OpenKey(ReadOnlySpan<byte> box, string label) => new(this.Open(box, label));

    // The same name always gives the same disguise, and nobody without the key can guess the name from it.
    public string Disguise(string name) => Convert.ToHexStringLower(HMACSHA256.HashData(this.bytes, Encoding.UTF8.GetBytes(name)))[..DisguiseLength];

    public void Dispose() => CryptographicOperations.ZeroMemory(this.bytes);
}
