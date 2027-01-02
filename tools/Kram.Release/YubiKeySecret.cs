using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Kram.Release;

// Lets the YubiKey compute the secret behind the quantum-safe key. Windows asks for PIN and touch.
internal static class YubiKeySecret
{
    // Hinkelstein created the key under this name, so the YubiKey finds it only there.
    private const string RelyingParty = "hinkelstein.internal";

    private const uint TimeoutMilliseconds = 120_000;
    private const uint FirstVersionWithSecret = 3;

    public static unsafe byte[] Derive(byte[] credential, byte[] salt)
    {
        var clientJson = Encoding.UTF8.GetBytes(
            $$"""{"type":"webauthn.get","challenge":"{{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}}","origin":"https://{{RelyingParty}}"}""");
        fixed (char* hash = WebAuthn.Sha256, type = WebAuthn.PublicKey)
        {
            fixed (byte* json = clientJson, id = credential, first = salt)
            {
                var clientData = new WebAuthn.ClientData { Version = 1, JsonLength = (uint)clientJson.Length, Json = json, HashAlgorithm = hash };
                var allowed = new WebAuthn.CredentialEx { Version = 1, IdLength = (uint)credential.Length, Id = id, CredentialType = type };
                var allowedItems = &allowed;
                var allowedList = new WebAuthn.CredentialList { Count = 1, Items = &allowedItems };
                var globalSalt = new WebAuthn.HmacSecretSalt { FirstLength = (uint)salt.Length, First = first };
                var salts = new WebAuthn.HmacSecretSaltValues { GlobalSalt = &globalSalt };
                var options = new WebAuthn.GetAssertionOptions
                {
                    Version = 6,
                    TimeoutMilliseconds = TimeoutMilliseconds,
                    Attachment = WebAuthn.CrossPlatform,
                    UserVerification = WebAuthn.UserVerificationRequired,
                    Flags = WebAuthn.RawHmacSecretSalts,
                    AllowCredentialList = &allowedList,
                    HmacSecretSaltValues = &salts,
                };
                return Ask(&clientData, &options);
            }
        }
    }

    private static unsafe byte[] Ask(WebAuthn.ClientData* clientData, WebAuthn.GetAssertionOptions* options)
    {
        WebAuthn.Assertion* answer = null;
        Marshal.ThrowExceptionForHR(WebAuthn.WebAuthNAuthenticatorGetAssertion(WebAuthn.GetForegroundWindow(), RelyingParty, clientData, options, &answer));
        try
        {
            return answer->Version >= FirstVersionWithSecret && answer->HmacSecret is not null && answer->HmacSecret->FirstLength > 0
                ? new ReadOnlySpan<byte>(answer->HmacSecret->First, (int)answer->HmacSecret->FirstLength).ToArray()
                : throw new CryptographicException("The YubiKey gave no secret.");
        }
        finally
        {
            WebAuthn.WebAuthNFreeAssertion(answer);
        }
    }
}
