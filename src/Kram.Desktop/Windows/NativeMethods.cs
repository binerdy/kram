using System.Runtime.InteropServices;

namespace Kram.Desktop.Windows;

internal static partial class NativeMethods
{
    [LibraryImport("wintrust.dll", EntryPoint = "WinVerifyTrust")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial int VerifyTrust(nint window, in Guid action, ref Trust trust);

    [LibraryImport("wintrust.dll", EntryPoint = "WTHelperProvDataFromStateData")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial nint GetTrustProvider(nint state);

    [LibraryImport("wintrust.dll", EntryPoint = "WTHelperGetProvSignerFromChain")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial nint GetTrustSigner(nint provider, uint signer, [MarshalAs(UnmanagedType.Bool)] bool isCounterSigner, uint counterSigner);

    [LibraryImport("wintrust.dll", EntryPoint = "WTHelperGetProvCertFromChain")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial nint GetTrustCertificate(nint signer, uint certificate);

    [StructLayout(LayoutKind.Sequential)]
    public struct Trust
    {
        public uint Size;
        public nint PolicyData;
        public nint SubjectData;
        public uint Dialog;
        public uint Revocation;
        public uint Subject;
        public nint File;
        public uint Action;
        public nint State;
        public nint Address;
        public uint Flags;
        public uint Context;
        public nint Settings;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct TrustFile
    {
        public uint Size;
        public nint Path;
        public nint Handle;
        public nint KnownSubject;
    }

    // Only the start of the C structure; nothing after it is read.
    [StructLayout(LayoutKind.Sequential)]
    public struct TrustCertificate
    {
        public uint Size;
        public nint Certificate;
    }
}
