using System.Security.Cryptography;
using Kram.Core.Foundation.Ssh;
using Org.BouncyCastle.Math.EC.Rfc8032;

namespace Kram.Tests.Support;

// Signs the way "ssh-keygen -Y sign" does with a key inside a YubiKey.
internal sealed class SoftwareSshKey(string kind = SoftwareSshKey.Ed25519Kind) : IDisposable
{
    public const string Ed25519Kind = "sk-ssh-ed25519@openssh.com";
    public const string EcdsaKind = "sk-ecdsa-sha2-nistp256@openssh.com";

    private const string Application = "ssh:";

    private readonly ECDsa ecdsaKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] ed25519Key = RandomNumberGenerator.GetBytes(Ed25519.SecretKeySize);

    public byte[] PrintPublicKey()
    {
        var key = new SshWriter().Text(kind);
        return (kind == Ed25519Kind ? key.Bytes(this.Ed25519Point()) : key.Text("nistp256").Bytes(this.EcdsaPoint())).Text(Application).ToArray();
    }

    public string Sign(byte[] message, string purpose, byte flags = 1)
    {
        byte[] signed = [.. "SSHSIG"u8, .. new SshWriter().Text(purpose).Text(string.Empty).Text("sha512").Bytes(SHA512.HashData(message)).ToArray()];
        byte[] answered = [.. SHA256.HashData("ssh:"u8), flags, 0, 0, 0, 7, .. SHA256.HashData(signed)];
        var proof = new SshWriter().Text(kind).Bytes(kind == Ed25519Kind ? this.SignWithEd25519(answered) : this.SignWithEcdsa(answered)).Byte(flags).Number(7);
        byte[] file = [.. "SSHSIG"u8, .. new SshWriter().Number(1).Bytes(this.PrintPublicKey()).Text(purpose).Text(string.Empty).Text("sha512").Bytes(proof.ToArray()).ToArray()];
        return $"-----BEGIN SSH SIGNATURE-----\n{Convert.ToBase64String(file, Base64FormattingOptions.InsertLineBreaks)}\n-----END SSH SIGNATURE-----\n";
    }

    public void Dispose() => this.ecdsaKey.Dispose();

    private byte[] Ed25519Point()
    {
        var point = new byte[Ed25519.PublicKeySize];
        Ed25519.GeneratePublicKey(this.ed25519Key, 0, point, 0);
        return point;
    }

    private byte[] EcdsaPoint()
    {
        var point = this.ecdsaKey.ExportParameters(includePrivateParameters: false).Q;
        return [4, .. point.X!, .. point.Y!];
    }

    private byte[] SignWithEd25519(byte[] answered)
    {
        var signature = new byte[Ed25519.SignatureSize];
        Ed25519.Sign(this.ed25519Key, 0, answered, 0, answered.Length, signature, 0);
        return signature;
    }

    private byte[] SignWithEcdsa(byte[] answered)
    {
        var numbers = this.ecdsaKey.SignData(answered, HashAlgorithmName.SHA256);
        return new SshWriter().Whole(numbers.AsSpan(0, 32)).Whole(numbers.AsSpan(32)).ToArray();
    }
}
