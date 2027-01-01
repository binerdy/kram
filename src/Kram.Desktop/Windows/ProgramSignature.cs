using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;

namespace Kram.Desktop.Windows;

// Asks Windows who signed a program and whether it is unchanged since.
[SupportedOSPlatform("windows")]
internal static unsafe class ProgramSignature
{
    private const string Organization = "2.5.4.10";
    private const uint NoDialog = 2;
    private const uint FromFile = 1;
    private const uint Verify = 1;
    private const uint Close = 2;

    private static readonly Guid Authenticode = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    public static bool IsFrom(string publisher, string path)
    {
        fixed (char* name = path)
        {
            var file = new NativeMethods.TrustFile { Size = (uint)sizeof(NativeMethods.TrustFile), Path = (nint)name };
            var trust = new NativeMethods.Trust { Size = (uint)sizeof(NativeMethods.Trust), Dialog = NoDialog, Subject = FromFile, File = (nint)(&file), Action = Verify };
            try
            {
                return NativeMethods.VerifyTrust(-1, Authenticode, ref trust) == 0 && SignerOf(trust.State) == publisher;
            }
            finally
            {
                trust.Action = Close;
                _ = NativeMethods.VerifyTrust(-1, Authenticode, ref trust);
            }
        }
    }

    private static string? SignerOf(nint state)
    {
        var provider = NativeMethods.GetTrustProvider(state);
        var signer = provider == 0 ? 0 : NativeMethods.GetTrustSigner(provider, 0, false, 0);
        var entry = signer == 0 ? 0 : NativeMethods.GetTrustCertificate(signer, 0);
        if (entry == 0)
        {
            return null;
        }

        using var certificate = new X509Certificate2(Marshal.PtrToStructure<NativeMethods.TrustCertificate>(entry).Certificate);
        return certificate.SubjectName.EnumerateRelativeDistinguishedNames()
            .FirstOrDefault(name => !name.HasMultipleElements && name.GetSingleElementType().Value == Organization)?.GetSingleElementValue();
    }
}
