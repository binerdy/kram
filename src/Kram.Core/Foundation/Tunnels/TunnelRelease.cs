using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Kram.Core.Foundation.Tunnels;

// One exact file of Cloudflare with its fingerprint.
public sealed partial record TunnelRelease(string Version, string Sha256, long Size)
{
    private const long MostSize = 200_000_000;
    private const string DigestKind = "sha256:";

    // The version Kram was tested with. It is also the oldest one that gets installed.
    public static TunnelRelease? BuiltIn { get; } = FileName switch
    {
        "cloudflared-windows-amd64.exe" => new("2026.12.2", "6957105ACAF646BD45A85F651057BDE93738A7124DC41D6324F8ABFE530A7264", 56006800),
        "cloudflared-linux-amd64" => new("2026.12.2", "758796D8FDEA3C095A6899865E50A7A80B99D12D63A6E0E881AC14DCB1DA51C2", 40733367),
        _ => null,
    };

    public Uri Address => new($"https://github.com/cloudflare/cloudflared/releases/download/{this.Version}/{FileName}", UriKind.Absolute);

    public int Megabytes => (int)Math.Round(this.Size / 1_000_000.0);

    private static string? FileName => true switch
    {
        _ when OperatingSystem.IsWindows() => "cloudflared-windows-amd64.exe",
        _ when OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid() && RuntimeInformation.OSArchitecture == Architecture.X64 => "cloudflared-linux-amd64",
        _ => null,
    };

    public bool IsNewerThan(string version) => System.Version.Parse(this.Version) > System.Version.Parse(version);

    // Null if GitHub does not describe the file well enough to check it.
    internal static TunnelRelease? From(GitHubRelease release)
    {
        var file = release.Assets.FirstOrDefault(asset => asset.Name == FileName);
        return file?.Digest is { } digest && Digest().IsMatch(digest) && Number().IsMatch(release.TagName) && file.Size is > 0 and <= MostSize
            ? new TunnelRelease(release.TagName, digest[DigestKind.Length..].ToUpperInvariant(), file.Size)
            : null;
    }

    [GeneratedRegex(@"^sha256:[0-9a-fA-F]{64}\z")]
    private static partial Regex Digest();

    [GeneratedRegex(@"^20[0-9]{2}\.[0-9]{1,2}\.[0-9]{1,3}\z")]
    private static partial Regex Number();
}
