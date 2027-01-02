using Kram.Core.Updates;

namespace Kram.App.Updating;

public static class ReleaseSource
{
    private static readonly Uri Address = new("https://github.com/binerdy/kram/releases/latest/download/", UriKind.Absolute);

    public static UpdateFinder CreateFinder()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Kram");
        return new UpdateFinder(http, Address, ReadSigners());
    }

    internal static IReadOnlyList<ReleaseSigner> ReadSigners()
    {
        using var file = typeof(ReleaseSource).Assembly.GetManifestResourceStream("release-signers.txt")!;
        using var reader = new StreamReader(file);
        return ReleaseSigner.ReadAll(reader.ReadToEnd());
    }
}
