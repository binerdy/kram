namespace Kram.Desktop;

internal static class DesktopFolders
{
    // KRAM_DATA lets you try things without touching your own notes.
    public static string Data { get; } = Environment.GetEnvironmentVariable("KRAM_DATA") ?? Path.Combine(Local, "KramData");

    // Apart from the notes, so a backup of the notes stays small.
    public static string Models { get; } = Environment.GetEnvironmentVariable("KRAM_MODELS") ?? Path.Combine(Local, "KramModels");

    public static IReadOnlyList<string> OtherModels { get; } =
    [
        Path.Combine(Local, "waygate", "ai", "models"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ollama", "models", "blobs"),
    ];

    private static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
}
