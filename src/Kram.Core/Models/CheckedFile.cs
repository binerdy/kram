namespace Kram.Core.Models;

// One exact file. Whatever arrives under this address is only used if it has this fingerprint.
public sealed record CheckedFile(string Address, string Sha256, long Size)
{
    public string Name => this.Address.Split('/')[^1];
}
