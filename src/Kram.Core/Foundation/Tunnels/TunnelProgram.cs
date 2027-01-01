using System.Security.Cryptography;
using System.Text.Json;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Foundation.Tunnels;

// Cloudflare's program for the tunnel. It is fetched once the user agreed and checked before every start.
public sealed class TunnelProgram(string folder, Func<string, bool> isFromCloudflare)
{
    private const int PartSize = 128 * 1024;

    private readonly string notePath = Path.Combine(folder, "cloudflared.json");

    public string File { get; } = Path.Combine(folder, OperatingSystem.IsWindows() ? "cloudflared.exe" : "cloudflared");

    // Null if it is missing or was changed since it was installed.
    public async Task<TunnelRelease?> FindInstalledAsync(CancellationToken cancellation)
    {
        if (!System.IO.File.Exists(this.File) || this.ReadNote() is not { } installed)
        {
            return null;
        }

        await using var content = System.IO.File.OpenRead(this.File);
        return Convert.ToHexString(await SHA256.HashDataAsync(content, cancellation).ConfigureAwait(false)) == installed.Sha256 ? installed : null;
    }

    public async Task InstallAsync(TunnelRelease release, HttpClient http, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);
        var loading = this.File + ".part";
        try
        {
            using var response = await http.GetAsync(release.Address, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using (var source = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false))
            {
                await SaveAsync(source, loading, release, cancellation).ConfigureAwait(false);
            }

            if (!isFromCloudflare(loading))
            {
                throw new CryptographicException("The downloaded cloudflared is not signed by Cloudflare, so it was thrown away.");
            }

            if (!OperatingSystem.IsWindows())
            {
                System.IO.File.SetUnixFileMode(loading, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            SafeFile.MovePatiently(loading, this.File);
            SafeFile.Write(this.notePath, JsonSerializer.SerializeToUtf8Bytes(release, TunnelsJson.Default.TunnelRelease));
        }
        finally
        {
            System.IO.File.Delete(loading);
        }
    }

    private static async Task SaveAsync(Stream source, string path, TunnelRelease release, CancellationToken cancellation)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var target = System.IO.File.Create(path);
        var part = new byte[PartSize];
        while (await source.ReadAsync(part, cancellation).ConfigureAwait(false) is var length and > 0)
        {
            hash.AppendData(part, 0, length);
            await target.WriteAsync(part.AsMemory(0, length), cancellation).ConfigureAwait(false);
            if (target.Length > release.Size)
            {
                break;
            }
        }

        if (Convert.ToHexString(hash.GetHashAndReset()) != release.Sha256)
        {
            throw new CryptographicException("The downloaded cloudflared is not the expected file, so it was thrown away.");
        }
    }

    private TunnelRelease? ReadNote()
    {
        try
        {
            return System.IO.File.Exists(this.notePath)
                ? JsonSerializer.Deserialize(System.IO.File.ReadAllBytes(this.notePath), TunnelsJson.Default.TunnelRelease)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
