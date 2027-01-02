namespace Kram.App.Settings;

// Lies on the disk unencrypted, so nothing about the notes belongs in here.
public sealed record AppSettings
{
    public string? Language { get; init; }

    public AppTheme Theme { get; init; }

    public int DailyCards { get; init; } = 30;

    public TimeOnly? ReminderTime { get; init; }

    public bool LooksForUpdates { get; init; } = true;

    public DateTimeOffset? LookedForUpdatesAt { get; init; }

    public string? NewestVersion { get; init; }

    // Tells the answers of this device apart from those of others.
    public string DeviceId { get; init; } = string.Empty;
}
