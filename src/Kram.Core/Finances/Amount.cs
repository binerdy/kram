using System.Globalization;

namespace Kram.Core.Finances;

// Reads amounts the way people, banks and spreadsheets write them: 12'345.50, 12.345,50 or Fr. 12 345.
public static class Amount
{
    private const int GroupSize = 3;

    private static readonly string[] Currencies = ["CHF", "SFr.", "Fr."];

    public static decimal? Read(string text)
    {
        var start = text.TrimStart();
        var currency = Currencies.FirstOrDefault(name => start.StartsWith(name, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        var plain = string.Concat(start[currency.Length..].Where(sign => sign is not ('\'' or '’') && !char.IsWhiteSpace(sign))).Replace('−', '-');
        var last = plain.LastIndexOfAny(['.', ',']);
        if (last >= 0)
        {
            var isGrouping = plain.Length - last - 1 == GroupSize || plain.IndexOf(plain[last], StringComparison.Ordinal) != last;
            plain = isGrouping ? WithoutMarks(plain) : $"{WithoutMarks(plain[..last])}.{plain[(last + 1)..]}";
        }

        return decimal.TryParse(plain, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ? amount : null;
    }

    private static string WithoutMarks(string text) => text.Replace(".", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal);
}
