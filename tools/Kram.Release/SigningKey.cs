using System.Diagnostics;
using System.Security.Cryptography;
using Kram.Core.Updates;

namespace Kram.Release;

// The two release keys that Hinkelstein's create-signing-key.ps1 made. The files in the folder are useless without the YubiKey.
internal sealed class SigningKey(string folder)
{
    public async Task<string> SignWithSshAsync(string path)
    {
        var signature = $"{path}.sig";
        File.Delete(signature);
        using var keygen = Process.Start(new ProcessStartInfo(
            Path.Combine(Environment.SystemDirectory, "OpenSSH", "ssh-keygen.exe"),
            ["-Y", "sign", "-f", Path.Combine(folder, "ssh"), "-n", ReleaseSigner.Purpose, path]))!;
        await keygen.WaitForExitAsync();
        return keygen.ExitCode == 0 ? await File.ReadAllTextAsync(signature) : throw new InvalidOperationException("ssh-keygen did not finish.");
    }

    public async Task<byte[]> SignHybridAsync(byte[] manifest)
    {
        var parts = (await File.ReadAllTextAsync(Path.Combine(folder, "hybrid"))).Trim().Split(' ');
        var secret = YubiKeySecret.Derive(Convert.FromBase64String(parts[0]), Convert.FromBase64String(parts[1]));
        try
        {
            return ReleaseSigner.Sign(manifest, secret);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }
}
