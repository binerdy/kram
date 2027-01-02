using System.Runtime.InteropServices;

namespace Kram.Release;

// The parts of webauthn.h we need. Names follow the header, so both can be compared line by line.
internal static partial class WebAuthn
{
    public const uint CrossPlatform = 2;
    public const uint UserVerificationRequired = 1;
    public const uint RawHmacSecretSalts = 0x00100000;
    public const string PublicKey = "public-key";
    public const string Sha256 = "SHA-256";

    [LibraryImport("webauthn.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static unsafe partial int WebAuthNAuthenticatorGetAssertion(
        nint window, string rpId, ClientData* clientData, GetAssertionOptions* options, Assertion** assertion);

    [LibraryImport("webauthn.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static unsafe partial void WebAuthNFreeAssertion(Assertion* assertion);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial nint GetForegroundWindow();

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct ClientData
    {
        public uint Version;
        public uint JsonLength;
        public byte* Json;
        public char* HashAlgorithm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Credential
    {
        public uint Version;
        public uint IdLength;
        public byte* Id;
        public char* CredentialType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Credentials
    {
        public uint Count;
        public Credential* Items;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct CredentialEx
    {
        public uint Version;
        public uint IdLength;
        public byte* Id;
        public char* CredentialType;
        public uint Transports;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct CredentialList
    {
        public uint Count;
        public CredentialEx** Items;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Extension
    {
        public char* Identifier;
        public uint Length;
        public void* Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Extensions
    {
        public uint Count;
        public Extension* Items;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct HmacSecretSalt
    {
        public uint FirstLength;
        public byte* First;
        public uint SecondLength;
        public byte* Second;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct HmacSecretSaltValues
    {
        public HmacSecretSalt* GlobalSalt;
        public uint SaltListCount;
        public void* SaltList;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct GetAssertionOptions
    {
        public uint Version;
        public uint TimeoutMilliseconds;
        public Credentials CredentialList;
        public Extensions Extensions;
        public uint Attachment;
        public uint UserVerification;
        public uint Flags;
        public char* U2fAppId;
        public int* U2fAppIdUsed;
        public Guid* CancellationId;
        public CredentialList* AllowCredentialList;
        public uint LargeBlobOperation;
        public uint LargeBlobLength;
        public byte* LargeBlob;
        public HmacSecretSaltValues* HmacSecretSaltValues;
        public int BrowserInPrivateMode;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Assertion
    {
        public uint Version;
        public uint AuthenticatorDataLength;
        public byte* AuthenticatorData;
        public uint SignatureLength;
        public byte* Signature;
        public Credential Credential;
        public uint UserIdLength;
        public byte* UserId;
        public Extensions Extensions;
        public uint LargeBlobLength;
        public byte* LargeBlob;
        public uint LargeBlobStatus;
        public HmacSecretSalt* HmacSecret;
        public uint UsedTransport;
    }
}
