using System.Security.Cryptography;

namespace Kram.Core.Syncing;

// The content of the QR code: where to call, and a secret that works once. Capital letters and digits make the squares larger.
internal sealed record LinkCode(Way Way, string Secret)
{
    private const string Start = "KRAM1";
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int SecretLength = 52;
    private const int PartCount = 4;

    public static string CreateSecret() => RandomNumberGenerator.GetString(Alphabet, SecretLength);

    public static LinkCode? Read(string text)
    {
        var parts = text.Trim().ToUpperInvariant().Split('/');
        return parts.Length == PartCount && parts[0] == Start && parts[3].Length == SecretLength && Way.Read(parts[1], parts[2]) is { } way
            ? new LinkCode(way, parts[3])
            : null;
    }

    public string Print() => $"{Start}/{this.Way.Print()}/{this.Secret}";
}
