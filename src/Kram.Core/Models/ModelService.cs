namespace Kram.Core.Models;

// An AI that somebody else runs.
public sealed record ModelService(Uri Address, string Model, string Key)
{
    private const string Version = "/v1";

    public string Name => this.Address.Host;

    // People paste the address with or without the version. Only https, because notes and the key travel there.
    public static Uri? ReadAddress(string text)
    {
        var plain = text.Trim().TrimEnd('/');
        var root = plain.EndsWith(Version, StringComparison.Ordinal) ? plain[..^Version.Length] : plain;
        return Uri.TryCreate($"{root}/", UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps ? address : null;
    }
}
