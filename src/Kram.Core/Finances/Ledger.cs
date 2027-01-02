using System.Globalization;

namespace Kram.Core.Finances;

// The balances of all accounts at the end of each year. One line per balance, so two devices can add different ones at the same time.
public sealed class Ledger
{
    private const char Divider = ';';
    private const int Parts = 4;
    private const int Earliest = 1900;
    private const int Latest = 2200;

    private readonly IReadOnlyList<Balance> balances;

    // Somebody may have written them by hand, or a newer Kram knows more. They are kept as they are.
    private readonly IReadOnlyList<string> unreadable;

    private Ledger(IEnumerable<Balance> balances, IReadOnlyList<string> unreadable)
    {
        this.balances = [.. balances.OrderBy(balance => balance.Year).ThenBy(balance => balance.Account.Kind).ThenBy(balance => balance.Account.Name, StringComparer.Ordinal)];
        this.unreadable = unreadable;
        this.Years = [.. this.balances.Select(balance => balance.Year).Distinct()];
    }

    public IReadOnlyList<int> Years { get; }

    public static Ledger Read(string text)
    {
        var balances = new Dictionary<(int Year, Account Account), Balance>();
        var unreadable = new List<string>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ReadLine(line) is { } balance)
            {
                balances[(balance.Year, balance.Account)] = balance;
            }
            else
            {
                unreadable.Add(line);
            }
        }

        return new Ledger(balances.Values, unreadable);
    }

    public string Print() => string.Join('\n', this.balances.Select(PrintLine).Concat(this.unreadable));

    public IReadOnlyList<Balance> In(int year) => [.. this.balances.Where(balance => balance.Year == year)];

    public decimal? Find(int year, Account account) => this.balances.FirstOrDefault(balance => balance.Year == year && balance.Account == account)?.Amount;

    public decimal WealthIn(int year) => this.In(year).Sum(balance => balance.Amount);

    public int? Before(int year) => this.Years.Where(known => known < year).Select(known => (int?)known).LastOrDefault();

    // Accounts of the year before that have no balance yet. One that was empty is taken as closed.
    public IReadOnlyList<Account> MissingIn(int year) => this.Before(year) is { } before
        ? [.. this.In(before).Where(balance => balance.Amount != 0 && this.Find(year, balance.Account) is null).Select(balance => balance.Account)]
        : [];

    // Whoever goes back in time most likely had the same accounts then.
    public IReadOnlyList<Account> AccountsFor(int year)
    {
        var known = this.In(year).Select(balance => balance.Account).ToList();
        var after = known.Count == 0 ? this.Years.Where(other => other > year).Take(1).SelectMany(this.In).Select(balance => balance.Account) : [];
        return [.. known.Concat(this.MissingIn(year)).Concat(after).Distinct().OrderBy(account => account.Kind).ThenBy(account => account.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public Ledger Set(int year, Account account, decimal? amount)
    {
        var others = this.balances.Where(balance => balance.Year != year || balance.Account != account);
        return new Ledger(amount is { } known ? others.Append(new Balance(year, account, known)) : others, this.unreadable);
    }

    public bool Has(Account account) => this.balances.Any(balance => balance.Account == account);

    public Ledger Rename(Account account, string name) => new(
        this.balances.Select(balance => balance.Account == account ? balance with { Account = account with { Name = name } } : balance),
        this.unreadable);

    private static Balance? ReadLine(string line)
    {
        var parts = line.Split(Divider, Parts);
        if (parts.Length != Parts
            || !int.TryParse(parts[0], CultureInfo.InvariantCulture, out var year)
            || year is < Earliest or > Latest
            || !Enum.TryParse<AccountKind>(parts[1], out var kind)
            || !Enum.IsDefined(kind)
            || !decimal.TryParse(parts[2], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
        {
            return null;
        }

        return new Balance(year, new Account(kind, parts[3]), amount);
    }

    // No space behind the dividers, or merging two devices would cut a line into pieces.
    private static string PrintLine(Balance balance) =>
        string.Create(CultureInfo.InvariantCulture, $"{balance.Year}{Divider}{balance.Account.Kind}{Divider}{balance.Amount}{Divider}{balance.Account.Name}");
}
