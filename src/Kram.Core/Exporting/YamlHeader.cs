using System.Text;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Exporting;

// The lines on top of an exported file, for every program that reads YAML. What is empty is left out.
internal sealed class YamlHeader
{
    private const string Border = "---\n";

    private readonly StringBuilder lines = new();

    public YamlHeader Add(string key, string value) => value.Length > 0 ? this.Write(key, Quote(value)) : this;

    public YamlHeader Add(string key, IReadOnlyCollection<string> values) => values.Count > 0 ? this.Write(key, $"[{string.Join(", ", values.Select(Quote))}]") : this;

    public YamlHeader Add(string key, DateTimeOffset time) => this.Write(key, UtcTime.Print(time));

    public string Above(string text) => $"{Border}{this.lines}{Border}\n{text}\n";

    // Without quotes, YAML would take "1984" for a number, "no" for false and a colon for the start of a new value.
    private static string Quote(string value)
    {
        var plain = string.Concat(value.ReplaceLineEndings(" ").Select(sign => char.IsControl(sign) ? ' ' : sign));
        return $"\"{plain.Replace("\\", @"\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
    }

    private YamlHeader Write(string key, string value)
    {
        this.lines.Append(key).Append(": ").Append(value).Append('\n');
        return this;
    }
}
