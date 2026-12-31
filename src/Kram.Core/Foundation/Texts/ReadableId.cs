using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Kram.Core.Foundation.Texts;

// Words of the first name plus random characters: "formal-fallacies-7k3m".
[SuppressMessage("Globalization", "CA1308", Justification = "Ids become file names, and those are easier to read in small letters.")]
public static class ReadableId
{
    private const string Alphabet = "23456789abcdefghjkmnpqrstvwxyz";
    private const int RandomLength = 4;
    private const int LongestStart = 48;

    public static string Create(string name, string fallback, Func<string, bool> isTaken)
    {
        var start = Simplify(name) is { Length: > 0 } simple ? simple : fallback;
        string id;
        do
        {
            id = $"{start}-{RandomNumberGenerator.GetString(Alphabet, RandomLength)}";
        }
        while (isTaken(id));

        return id;
    }

    private static string Simplify(string name)
    {
        var spelled = name.ToLowerInvariant()
            .Replace("ä", "ae", StringComparison.Ordinal)
            .Replace("ö", "oe", StringComparison.Ordinal)
            .Replace("ü", "ue", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);
        var simple = new StringBuilder();
        foreach (var character in spelled.Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                simple.Append(character);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && simple.Length > 0 && simple[^1] != '-')
            {
                simple.Append('-');
            }
        }

        var whole = simple.ToString();
        return whole[..Math.Min(whole.Length, LongestStart)].Trim('-');
    }
}
