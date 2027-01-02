using System.Text;

namespace Kram.Core.Updates;

// Trusts neither GitHub nor the network, only the signers built into this app.
public sealed class UpdateFinder(HttpClient http, Uri releases, IReadOnlyList<ReleaseSigner> signers)
{
    private const int LargestDescription = 1024 * 1024;

    public bool CanUpdate => signers.Count > 0;

    public async Task<ReleaseManifest?> FindNewerAsync(string installed, CancellationToken cancellation)
    {
        if (!this.CanUpdate || ReleaseVersion.Parse(installed) is not { } current)
        {
            return null;
        }

        var manifest = await this.ReadAsync(ReleaseManifest.FileName, cancellation).ConfigureAwait(false);
        var sshSignature = await this.ReadAsync($"{ReleaseManifest.FileName}.sig", cancellation).ConfigureAwait(false);
        var hybridSignature = await this.ReadAsync($"{ReleaseManifest.FileName}.pqsig", cancellation).ConfigureAwait(false);
        if (!signers.Any(signer => signer.HasSigned(manifest, Encoding.ASCII.GetString(sshSignature), hybridSignature)))
        {
            throw new UpdateException("The update is not signed by the developer and was refused.");
        }

        var release = ReleaseManifest.Read(manifest);
        return ReleaseVersion.Parse(release.Version) is { } offered && offered > current ? release : null;
    }

    public async Task DownloadAsync(ReleaseManifest release, string name, string folder, CancellationToken cancellation)
    {
        var expected = release.Files.FirstOrDefault(file => file.Name == name) ?? throw new UpdateException($"{name} is not part of the release.");
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, Path.GetFileName(expected.Name));
        var file = new FileStream(target, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        await using (file.ConfigureAwait(false))
        {
            using var response = await http.GetAsync(new Uri(releases, name), HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var source = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                await CopyAsync(source, file, expected.Size, cancellation).ConfigureAwait(false);
            }

            file.Position = 0;
            if (await release.IsGenuineAsync(name, file, cancellation).ConfigureAwait(false))
            {
                return;
            }
        }

        File.Delete(target);
        throw new UpdateException("The downloaded update differs from what was signed and was deleted.");
    }

    // Stops soon after the signed size, so nobody can fill the disk with an endless download.
    private static async Task CopyAsync(Stream source, Stream target, long size, CancellationToken cancellation)
    {
        var buffer = new byte[81920];
        while (target.Position <= size && await source.ReadAsync(buffer, cancellation).ConfigureAwait(false) is var count and > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, count), cancellation).ConfigureAwait(false);
        }
    }

    private async Task<byte[]> ReadAsync(string name, CancellationToken cancellation)
    {
        using var response = await http.GetAsync(new Uri(releases, name), HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > LargestDescription)
        {
            throw new UpdateException("The release description is too large.");
        }

        await response.Content.LoadIntoBufferAsync(LargestDescription, cancellation).ConfigureAwait(false);
        return await response.Content.ReadAsByteArrayAsync(cancellation).ConfigureAwait(false);
    }
}
