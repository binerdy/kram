using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Math.EC.Rfc8032;

namespace Kram.Core.Foundation.Signing;

// Ed25519 and ML-DSA together: a forger would have to break both. The labels are those of Hinkelstein, so its release key gives the same public key here.
internal sealed class HybridSigningKey : IDisposable
{
    public const int PublicKeySize = Ed25519PublicKeySize + MLDsaPublicKeySize;
    public const int SignatureSize = Ed25519SignatureSize + MLDsaSignatureSize;

    private const int Ed25519PublicKeySize = 32;
    private const int Ed25519SignatureSize = 64;
    private const int Ed25519SeedSize = 32;
    private const int MLDsaPublicKeySize = 1952;
    private const int MLDsaSignatureSize = 3309;
    private const int MLDsaSeedSize = 32;

    private readonly byte[] material;
    private readonly MLDsaPrivateKeyParameters mlDsa;

    private HybridSigningKey(byte[] material)
    {
        this.material = material;
        this.mlDsa = MLDsaPrivateKeyParameters.FromSeed(MLDsaParameters.ml_dsa_65, material[Ed25519SeedSize..]);

        var publicKey = new byte[PublicKeySize];
        Ed25519.GeneratePublicKey(material.AsSpan(0, Ed25519SeedSize), publicKey);
        this.mlDsa.GetPublicKeyEncoded().CopyTo(publicKey, Ed25519PublicKeySize);
        this.PublicKey = publicKey;
    }

    public ReadOnlyMemory<byte> PublicKey { get; }

    public static HybridSigningKey FromSeed(ReadOnlySpan<byte> seed)
    {
        var material = new byte[Ed25519SeedSize + MLDsaSeedSize];
        HKDF.DeriveKey(HashAlgorithmName.SHA512, seed, material, salt: [], info: "hinkelstein/hybrid-signing-key/v1"u8);
        return new HybridSigningKey(material);
    }

    public static bool Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature, string context)
    {
        if (publicKey.Length != PublicKeySize || signature.Length != SignatureSize)
        {
            return false;
        }

        var framed = Frame(message, context);
        var classic = Ed25519.Verify(
            signature[..Ed25519SignatureSize].ToArray(), 0, publicKey[..Ed25519PublicKeySize].ToArray(), 0, framed, 0, framed.Length);

        var verifier = new MLDsaSigner(MLDsaParameters.ml_dsa_65, deterministic: true);
        verifier.Init(
            forSigning: false,
            MLDsaPublicKeyParameters.FromEncoding(MLDsaParameters.ml_dsa_65, publicKey[Ed25519PublicKeySize..].ToArray()));
        verifier.BlockUpdate(framed);
        return verifier.VerifySignature(signature[Ed25519SignatureSize..].ToArray()) && classic;
    }

    public byte[] Sign(ReadOnlySpan<byte> message, string context)
    {
        var framed = Frame(message, context);
        var classic = new byte[Ed25519SignatureSize];
        Ed25519.Sign(this.material, 0, framed, 0, framed.Length, classic, 0);

        var signer = new MLDsaSigner(MLDsaParameters.ml_dsa_65, deterministic: true);
        signer.Init(forSigning: true, this.mlDsa);
        signer.BlockUpdate(framed);
        return [.. classic, .. signer.GenerateSignature()];
    }

    public void Dispose() => CryptographicOperations.ZeroMemory(this.material);

    private static byte[] Frame(ReadOnlySpan<byte> message, string context) =>
        [.. "hinkelstein/signature/v1\0"u8, .. SHA256.HashData(Encoding.UTF8.GetBytes(context)), .. message];
}
