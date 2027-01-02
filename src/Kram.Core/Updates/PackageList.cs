using System.Text.Json;

namespace Kram.Core.Updates;

// Velopack's list of the packages for one system. Their names follow no common pattern, so the list has to be read.
public static class PackageList
{
    public static string NameFor(string channel) => $"releases.{channel}.json";

    public static IReadOnlyList<string> Read(string json)
    {
        using var list = JsonDocument.Parse(json);
        return [.. list.RootElement.GetProperty("Assets").EnumerateArray().Select(package => package.GetProperty("FileName").GetString()!)];
    }
}
