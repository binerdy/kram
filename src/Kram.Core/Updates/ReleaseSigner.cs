using Kram.Core.Foundation.Signing;

namespace Kram.Core.Updates;

// The two public keys of one YubiKey that may sign releases.
public sealed record ReleaseSigner(ReadOnlyMemory<byte> SshKey, ReadOnlyMemory<byte> HybridKey)
{
    // The same YubiKey signs Hinkelstein too; this name keeps a release of one app from passing as one of the other.
    public const string Purpose = "kram-release";

    // One signer per line: the SSH key in base64, a space, the hybrid key in base64.
    public static IReadOnlyList<ReleaseSigner> ReadAll(string text) =>
        [.. text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith('#', StringComparison.Ordinal))
            .Select(line => line.Split(' '))
            .Select(parts => new ReleaseSigner(Convert.FromBase64String(parts[0]), Convert.FromBase64String(parts[1])))];

    public static byte[] PublicKeyOf(ReadOnlySpan<byte> secret)
    {
        using var key = HybridSigningKey.FromSeed(secret);
        return key.PublicKey.ToArray();
    }

    public static byte[] Sign(ReadOnlySpan<byte> manifest, ReadOnlySpan<byte> secret)
    {
        using var key = HybridSigningKey.FromSeed(secret);
        return key.Sign(manifest, Purpose);
    }

    // The SSH signature never left the YubiKey; the hybrid one also holds against quantum computers. Both have to be right.
    public bool HasSigned(ReadOnlySpan<byte> manifest, string sshSignature, ReadOnlySpan<byte> hybridSignature) =>
        SshSignature.IsValid(sshSignature, manifest, this.SshKey.Span)
        && HybridSigningKey.Verify(this.HybridKey.Span, manifest, hybridSignature, Purpose);
}
