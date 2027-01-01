using System.Globalization;
using System.Text.Json;

namespace Kram.App.Foundation;

// A new language needs one more JSON file next to en.json and an entry here.
public static class Texts
{
    public const string Fallback = "en";

    private const string One = ".one";
    private const string Phone = ".phone";

    private static Dictionary<string, string> current = Load(Fallback);

    public static IReadOnlyDictionary<string, string> Languages { get; } = new Dictionary<string, string>
    {
        ["en"] = "English",
        ["de"] = "Deutsch",
    };

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(Fallback);

    // Some sentences only make sense on a computer and have another wording for phones.
    public static bool IsOnPhone { get; set; }

    public static void Use(string? language)
    {
        var wanted = language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var chosen = Languages.ContainsKey(wanted) ? wanted : Fallback;
        current = Load(chosen);
        Culture = CultureInfo.CurrentCulture.TwoLetterISOLanguageName == chosen ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(chosen);
    }

    public static string Get(string key) => IsOnPhone && current.TryGetValue(key + Phone, out var text) ? text : current.GetValueOrDefault(key, key);

    public static string Format(string key, params object?[] values) => string.Format(Culture, Get(values is [1] && current.ContainsKey(key + One) ? key + One : key), values);

    public static string Date(DateTimeOffset time) => time.ToLocalTime().ToString("d", Culture);

    public static string Ago(DateTimeOffset? time)
    {
        if (time is not { } moment)
        {
            return Get("time.never");
        }

        var passed = TimeProvider.System.GetUtcNow() - moment;
        return passed switch
        {
            { TotalMinutes: < 1 } => Get("time.now"),
            { TotalHours: < 1 } => Format("time.minutes", (int)passed.TotalMinutes),
            { TotalDays: < 1 } => Format("time.hours", (int)passed.TotalHours),
            { TotalDays: < 14 } => Format("time.days", (int)passed.TotalDays),
            _ => Date(moment),
        };
    }

    internal static Dictionary<string, string> Load(string language)
    {
        using var file = typeof(Texts).Assembly.GetManifestResourceStream($"Texts.{language}.json")!;
        return JsonSerializer.Deserialize(file, TextsJson.Default.DictionaryStringString)!;
    }
}
