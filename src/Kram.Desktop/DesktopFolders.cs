namespace Kram.Desktop;

internal static class DesktopFolders
{
    // KRAM_DATA lets you try things without touching your own notes.
    public static string Data { get; } = Environment.GetEnvironmentVariable("KRAM_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "KramData");
}
