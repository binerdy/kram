using System.Security.Cryptography;

namespace Kram.Core.Foundation.Networking;

// The pattern NNpsk0 of the Noise protocol: both sides already share a secret and add a fresh one to it for this connection.
// Whoever does not know the shared secret gets no answer, and recorded connections stay closed even if it leaks one day.
internal static class Handshake
{
    private const int NonceSize = 32;
    private const int TagSize = HMACSHA256.HashSizeInBytes;
    private const int LargestMessage = 1024;

    private static ReadOnlySpan<byte> Magic => "KRAM1"u8;

    public static async Task<SecureChannel> CallAsync(Stream stream, byte[] shared, CancellationToken cancellation)
    {
        var wire = new Wire(stream);
        using var fresh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] opening = [.. Magic, .. nonce, .. TagOf(shared, nonce), .. fresh.ExportSubjectPublicKeyInfo()];
        await wire.WriteAsync(opening, cancellation).ConfigureAwait(false);
        var reply = await wire.ReadAsync(LargestMessage, cancellation).ConfigureAwait(false);
        return new SecureChannel(wire, Combine(fresh, reply, shared, opening, reply), isCaller: true);
    }

    // Finds out by the secret who is calling.
    public static async Task<(T Caller, SecureChannel Channel)> AnswerAsync<T>(Stream stream, IReadOnlyList<(T Caller, byte[] Shared)> known, CancellationToken cancellation)
    {
        var wire = new Wire(stream);
        var opening = await wire.ReadAsync(LargestMessage, cancellation).ConfigureAwait(false);
        var tagStart = Magic.Length + NonceSize;
        if (opening.Length <= tagStart + TagSize || !opening.AsSpan().StartsWith(Magic))
        {
            throw new InvalidDataException("This is not Kram.");
        }

        var nonce = opening[Magic.Length..tagStart];
        var place = known.Select(candidate => CryptographicOperations.FixedTimeEquals(TagOf(candidate.Shared, nonce), opening.AsSpan(tagStart, TagSize))).ToList().IndexOf(true);
        if (place < 0)
        {
            throw new InvalidDataException("A stranger is calling.");
        }

        using var fresh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var reply = fresh.ExportSubjectPublicKeyInfo();
        var secret = Combine(fresh, opening.AsSpan(tagStart + TagSize), known[place].Shared, opening, reply);
        await wire.WriteAsync(reply, cancellation).ConfigureAwait(false);
        return (known[place].Caller, new SecureChannel(wire, secret, isCaller: false));
    }

    private static byte[] TagOf(byte[] shared, byte[] nonce) => HMACSHA256.HashData(shared, (byte[])[.. "Kram handshake"u8, .. nonce]);

    private static byte[] Combine(ECDiffieHellman mine, ReadOnlySpan<byte> theirs, byte[] shared, byte[] opening, byte[] reply)
    {
        using var other = ECDiffieHellman.Create();
        other.ImportSubjectPublicKeyInfo(theirs, out _);
        var agreed = mine.DeriveKeyFromHash(other.PublicKey, HashAlgorithmName.SHA256);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, [.. agreed, .. shared], HMACSHA256.HashSizeInBytes, SHA256.HashData([.. opening, .. reply]), [.. "Kram connection"u8]);
    }
}
