namespace Kram.Core.Syncing;

// Where a linked device can be reached right now. No secret: only linked devices get an answer there.
internal sealed record SyncCode(Way Way, string Device)
{
    private const string Start = "KRAMSYNC1";
    private const int PartCount = 4;

    public static SyncCode? Read(string text)
    {
        var parts = text.Trim().Split('/');
        return parts.Length == PartCount && parts[0].Equals(Start, StringComparison.OrdinalIgnoreCase) && Way.Read(parts[1], parts[2]) is { } way
            ? new SyncCode(way, parts[3])
            : null;
    }

    public string Print() => $"{Start}/{this.Way.Print()}/{this.Device.ToUpperInvariant()}";
}
