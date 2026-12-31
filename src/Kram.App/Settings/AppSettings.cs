namespace Kram.App.Settings;

// Lies on the disk unencrypted, so nothing about the notes belongs in here.
public sealed record AppSettings
{
    public string? Language { get; init; }

    public AppTheme Theme { get; init; }

    public int DailyCards { get; init; } = 30;

    public TimeOnly? ReminderTime { get; init; }

    // Null lets Kram take the first model that can do it.
    public string? WritingModel { get; init; }

    public string? ComparingModel { get; init; }

    // Tells the answers of this device apart from those of others.
    public string DeviceId { get; init; } = string.Empty;
}
