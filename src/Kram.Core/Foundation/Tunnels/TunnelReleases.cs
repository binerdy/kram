using System.Text.Json;

namespace Kram.Core.Foundation.Tunnels;

public static class TunnelReleases
{
    private const int LargestDescription = 1024 * 1024;

    private static readonly Uri Newest = new("https://api.github.com/repos/cloudflare/cloudflared/releases/latest", UriKind.Absolute);

    public static async Task<TunnelRelease?> FindNewestAsync(HttpClient http, CancellationToken cancellation)
    {
        using var response = await http.GetAsync(Newest, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(LargestDescription, cancellation).ConfigureAwait(false);
        var description = await response.Content.ReadAsByteArrayAsync(cancellation).ConfigureAwait(false);
        return JsonSerializer.Deserialize(description, TunnelsJson.Default.GitHubRelease) is { } release ? TunnelRelease.From(release) : null;
    }
}
