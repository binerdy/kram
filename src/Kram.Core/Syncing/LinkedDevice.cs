namespace Kram.Core.Syncing;

// Another device of the same person. Key is the secret that only these two know; Round counts how often they met.
public sealed record LinkedDevice(string Id, string Name, ReadOnlyMemory<byte> Key, string Address, int Port)
{
    public int Round { get; init; }

    public DateTimeOffset? LastSync { get; init; }
}
