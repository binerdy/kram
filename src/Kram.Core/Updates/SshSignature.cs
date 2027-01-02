using System.Buffers.Binary;
using System.Security.Cryptography;
using Kram.Core.Foundation.Ssh;
using Org.BouncyCastle.Math.EC.Rfc8032;

namespace Kram.Core.Updates;

// Checks what "ssh-keygen -Y sign" makes with a YubiKey (OpenSSH, PROTOCOL.sshsig and PROTOCOL.u2f).
internal static class SshSignature
{
    private const string Ed25519Name = "sk-ssh-ed25519@openssh.com";
    private const string EcdsaName = "sk-ecdsa-sha2-nistp256@openssh.com";
    private const byte Touched = 1;

    private static ReadOnlySpan<byte> Magic => "SSHSIG"u8;

    public static bool IsValid(string armored, ReadOnlySpan<byte> message, ReadOnlySpan<byte> trustedKey)
    {
        try
        {
            return Check(Unarmor(armored), message, trustedKey);
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or OverflowException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private static bool Check(byte[] signature, ReadOnlySpan<byte> message, ReadOnlySpan<byte> trustedKey)
    {
        var reader = new SshReader(signature);
        var isKnownFormat = reader.Take(Magic.Length).Span.SequenceEqual(Magic) && reader.Number() == 1;
        var key = reader.Bytes();
        var purpose = reader.Text();
        reader.Bytes();
        var hashName = reader.Text();
        var proof = new SshReader(reader.Bytes());
        if (!isKnownFormat || !key.Span.SequenceEqual(trustedKey) || purpose != ReleaseSigner.Purpose || hashName != "sha512")
        {
            return false;
        }

        var signed = new SshWriter().Text(purpose).Bytes([]).Text(hashName).Bytes(SHA512.HashData(message)).ToArray();
        return CheckProof(new SshReader(key), proof, [.. Magic, .. signed]);
    }

    private static bool CheckProof(SshReader key, SshReader proof, byte[] preimage)
    {
        var name = key.Text();
        if (proof.Text() != name)
        {
            return false;
        }

        var publicKey = ReadPublicKey(key, name);
        var application = key.Bytes();
        var signature = proof.Bytes();
        var flags = proof.Byte();
        var counter = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(counter, proof.Number());
        byte[] answered = [.. SHA256.HashData(application.Span), flags, .. counter, .. SHA256.HashData(preimage)];
        return (flags & Touched) != 0
            && (name == Ed25519Name
                ? Ed25519.Verify(signature.ToArray(), 0, publicKey, 0, answered, 0, answered.Length)
                : IsValidEcdsa(publicKey, new SshReader(signature), answered));
    }

    private static byte[] ReadPublicKey(SshReader key, string name)
    {
        if (name is not (Ed25519Name or EcdsaName))
        {
            throw new InvalidDataException("Only keys inside a YubiKey may sign releases.");
        }

        if (name == EcdsaName)
        {
            key.Text();
        }

        return key.Bytes().ToArray();
    }

    private static bool IsValidEcdsa(byte[] point, SshReader signature, byte[] answered)
    {
        const int Size = 32;
        using var key = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = point[1..(Size + 1)], Y = point[(Size + 1)..] },
        });
        byte[] numbers = [.. Pad(signature.Bytes().Span, Size), .. Pad(signature.Bytes().Span, Size)];
        return key.VerifyData(answered, numbers, HashAlgorithmName.SHA256);
    }

    private static byte[] Pad(ReadOnlySpan<byte> number, int size)
    {
        var digits = number.TrimStart((byte)0);
        var padded = new byte[size];
        digits.CopyTo(padded.AsSpan(size - digits.Length));
        return padded;
    }

    private static byte[] Unarmor(string armored) =>
        Convert.FromBase64String(string.Concat(armored.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith("-----", StringComparison.Ordinal))));
}
