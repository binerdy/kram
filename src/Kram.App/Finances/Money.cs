using Kram.App.Foundation;
using Kram.Core.Finances;

namespace Kram.App.Finances;

internal static class Money
{
    public static string Print(decimal amount) => amount.ToString("N0", Texts.Culture);

    public static string PrintExactly(decimal amount) => amount.ToString(decimal.IsInteger(amount) ? "N0" : "N2", Texts.Culture);

    public static string PrintChange(decimal now, decimal before)
    {
        var change = (now - before).ToString("+#,0;−#,0;±0", Texts.Culture);
        return before > 0 ? $"{change} ({((now - before) / before).ToString("+0.0 %;−0.0 %;0 %", Texts.Culture)})" : change;
    }

    // Without breaking the line between a name and its amount.
    public static string PrintPart(AccountKind kind, decimal amount) => $"{NameOf(kind)} {Print(amount)}".Replace(' ', '\u00a0');

    public static string NameOf(AccountKind kind) => Texts.Get($"finance.{kind}");
}
