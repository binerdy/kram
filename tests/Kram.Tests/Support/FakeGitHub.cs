using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Kram.Tests.Support;

// Stands in for the release page of cloudflared.
internal sealed class FakeGitHub : HttpMessageHandler
{
    private static readonly string FileName = OperatingSystem.IsWindows() ? "cloudflared-windows-amd64.exe" : "cloudflared-linux-amd64";
    private static readonly byte[] Program = "a program"u8.ToArray();

    public string Version { get; set; } = "2099.1.0";

    public string? Digest { get; set; }

    public bool IsOffline { get; set; }

    public int Searches { get; private set; }

    public string Description =>
        $$"""{ "tag_name": "{{this.Version}}", "draft": false, "assets": [{ "name": "other", "size": 1, "digest": null }, { "name": "{{FileName}}", "size": {{Program.Length}}, "digest": "{{this.Digest ?? $"sha256:{Convert.ToHexStringLower(SHA256.HashData(Program))}"}}" }] }""";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (this.IsOffline)
        {
            throw new HttpRequestException("Offline");
        }

        var isSearch = request.RequestUri!.Host == "api.github.com";
        this.Searches += isSearch ? 1 : 0;
        var isFile = request.RequestUri.AbsoluteUri == $"https://github.com/cloudflare/cloudflared/releases/download/{this.Version}/{FileName}";
        return Task.FromResult(new HttpResponseMessage(isSearch || isFile ? HttpStatusCode.OK : HttpStatusCode.NotFound)
        {
            Content = new ByteArrayContent(isSearch ? Encoding.UTF8.GetBytes(this.Description) : Program),
        });
    }
}
