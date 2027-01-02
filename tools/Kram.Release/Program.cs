using Kram.Core.Updates;

namespace Kram.Release;

// Run through sign-release.ps1.
internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not [var tag, var folder, var keyFolder, var signersFile] || ReleaseVersion.Parse(tag) is null)
        {
            await Console.Error.WriteLineAsync("Use sign-release.ps1 with a version such as 2026-12-27.17.");
            return 2;
        }

        var manifest = (await ReleaseManifest.DescribeAsync(tag, folder, CancellationToken.None)).Print();
        var path = Path.Combine(folder, ReleaseManifest.FileName);
        await File.WriteAllBytesAsync(path, manifest);

        var key = new SigningKey(keyFolder);
        var sshSignature = await key.SignWithSshAsync(path);
        var hybridSignature = await key.SignHybridAsync(manifest);
        await File.WriteAllBytesAsync($"{path}.pqsig", hybridSignature);

        // What the installed apps would refuse must never be published.
        var isAccepted = ReleaseSigner.ReadAll(await File.ReadAllTextAsync(signersFile)).Any(signer => signer.HasSigned(manifest, sshSignature, hybridSignature));
        await Console.Out.WriteLineAsync(isAccepted ? $"{tag} is signed." : "The apps would refuse this signature. Is this the right YubiKey?");
        return isAccepted ? 0 : 1;
    }
}
