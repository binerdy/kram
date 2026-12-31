using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Kram.Core.Models;

internal static class Download
{
    private const int PieceSize = 128 * 1024;

    // An interrupted download goes on where it stopped.
    public static async Task LoadAsync(HttpClient http, CheckedFile file, string target, Action<long> loaded, CancellationToken cancellation)
    {
        var unfinished = $"{target}.part";
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        try
        {
            if (LengthOf(unfinished) < file.Size)
            {
                await ContinueAsync(http, file, unfinished, loaded, cancellation).ConfigureAwait(false);
            }

            loaded(LengthOf(unfinished));
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            throw new ModelException(ModelProblem.DownloadStopped, exception);
        }

        if (!await IsGenuineAsync(file, unfinished, cancellation).ConfigureAwait(false))
        {
            File.Delete(unfinished);
            throw new ModelException(ModelProblem.WrongFile);
        }

        File.Move(unfinished, target, overwrite: true);
    }

    public static async Task<bool> IsGenuineAsync(CheckedFile file, string path, CancellationToken cancellation)
    {
        if (LengthOf(path) != file.Size)
        {
            return false;
        }

        var content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, PieceSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using (content.ConfigureAwait(false))
        {
            return Convert.ToHexStringLower(await SHA256.HashDataAsync(content, cancellation).ConfigureAwait(false)) == file.Sha256;
        }
    }

    public static long LengthOf(string path) => new FileInfo(path) is { Exists: true } info ? info.Length : 0;

    private static async Task ContinueAsync(HttpClient http, CheckedFile file, string unfinished, Action<long> loaded, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(file.Address, UriKind.Absolute));
        var already = LengthOf(unfinished);
        request.Headers.Range = already > 0 ? new RangeHeaderValue(already, null) : null;
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var isContinued = response.StatusCode == HttpStatusCode.PartialContent;
        var target = new FileStream(unfinished, isContinued ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, PieceSize, useAsync: true);
        await using (target.ConfigureAwait(false))
        {
            var source = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                var piece = new byte[PieceSize];
                int count;
                while (target.Position <= file.Size && (count = await source.ReadAsync(piece, cancellation).ConfigureAwait(false)) > 0)
                {
                    await target.WriteAsync(piece.AsMemory(0, count), cancellation).ConfigureAwait(false);
                    loaded(target.Position);
                }
            }
        }
    }
}
