namespace Kram.Core.Foundation.Storage;

// A crash in the middle of writing leaves the old file untouched.
public static class SafeFile
{
    private const int Attempts = 12;

    public static void Write(string path, ReadOnlySpan<byte> content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var unfinished = $"{path}.new";
        using (var file = new FileStream(unfinished, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            file.Write(content);
            file.Flush(flushToDisk: true);
        }

        MovePatiently(unfinished, path);
    }

    public static void MovePatiently(string from, string to) => TryPatiently(() => File.Move(from, to, overwrite: true));

    public static void Delete(string path) => TryPatiently(() =>
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    });

    // Virus scanners on Windows hold on to fresh files for a moment.
    private static void TryPatiently(Action work)
    {
        var attempt = 1;
        while (true)
        {
            try
            {
                work();
                return;
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException or IOException && attempt < Attempts)
            {
                Thread.Sleep(attempt * 5);
                attempt++;
            }
        }
    }
}
