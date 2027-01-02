using Kram.Core.Finances;

namespace Kram.App.Finances;

// One bar per year. The line helps to read how high they are and stands at a round number.
public sealed record WealthChart(IReadOnlyList<YearBar> Bars, double LineHeight, string LineLabel)
{
    private const int MostLabels = 7;

    private static readonly decimal[] Steps = [5, 2, 1];

    public static double Height => 140;

    public static WealthChart? Draw(Ledger ledger, IReadOnlyList<YearRow> rows)
    {
        var highest = ledger.Years.Select(year => Positive(ledger, year).Sum(balance => balance.Amount)).DefaultIfEmpty().Max();
        if (ledger.Years.Count < 2 || highest <= 0)
        {
            return null;
        }

        double Scale(decimal amount) => (double)(amount / highest) * Height;
        double Part(int year, AccountKind kind) => Scale(Positive(ledger, year).Where(balance => balance.Account.Kind == kind).Sum(balance => balance.Amount));

        var (first, last) = (ledger.Years[0], ledger.Years[^1]);
        var labelEvery = ((last - first) / MostLabels) + 1;
        var bars = Enumerable.Range(first, last - first + 1).Select(year => new YearBar(
            year,
            (last - year) % labelEvery == 0 ? $"{year}" : string.Empty,
            rows.FirstOrDefault(row => row.Year == year) is { } row ? $"{year}: {row.Wealth}\n{row.Parts}" : $"{year}",
            Part(year, AccountKind.Bank),
            Part(year, AccountKind.Investments),
            Part(year, AccountKind.PensionFund),
            Part(year, AccountKind.Pillar3a)));
        var line = RoundBelow(highest);
        return new WealthChart([.. bars], Scale(line), Money.Print(line));
    }

    private static IEnumerable<Balance> Positive(Ledger ledger, int year) => ledger.In(year).Where(balance => balance.Amount > 0);

    private static decimal RoundBelow(decimal amount)
    {
        var size = 1m;
        while (size * 10 <= amount)
        {
            size *= 10;
        }

        return size * Steps.FirstOrDefault(step => step * size <= amount, 1);
    }
}
