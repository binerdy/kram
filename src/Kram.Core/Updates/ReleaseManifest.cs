using System.Security.Cryptography;
using System.Text.Json;

namespace Kram.Core.Updates;

public sealed record ReleaseManifest(string Version, IReadOnlyList<ReleaseFile> Files)
{
    public const string FileName = "release.json";

    public static async Task<ReleaseManifest> DescribeAsync(string version, string folder, CancellationToken cancellation)
    {
        var files = new List<ReleaseFile>();
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles().Where(file => !IsPartOfSignature(file.Name)).OrderBy(file => file.Name, StringComparer.Ordinal))
        {
            var content = file.OpenRead();
            await using (content.ConfigureAwait(false))
            {
                files.Add(new ReleaseFile(file.Name, file.Length, Convert.ToHexString(await SHA512.HashDataAsync(content, cancellation).ConfigureAwait(false))));
            }
        }

        return new ReleaseManifest(version, files);
    }

    public static ReleaseManifest Read(ReadOnlySpan<byte> json) =>
        JsonSerializer.Deserialize(json, UpdatesJson.Default.ReleaseManifest) ?? throw new InvalidDataException("The release description is empty.");

    public byte[] Print() => JsonSerializer.SerializeToUtf8Bytes(this, UpdatesJson.Default.ReleaseManifest);

    public async Task<bool> IsGenuineAsync(string name, Stream content, CancellationToken cancellation) =>
        this.Files.FirstOrDefault(file => file.Name == name) is { } expected
        && Convert.ToHexString(await SHA512.HashDataAsync(content, cancellation).ConfigureAwait(false)) == expected.Sha512;

    private static bool IsPartOfSignature(string name) => name.StartsWith(FileName, StringComparison.Ordinal);
}
