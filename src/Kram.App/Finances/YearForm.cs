using Kram.Core.Finances;

namespace Kram.App.Finances;

// All accounts at the end of one year, to be filled in.
public sealed class YearForm
{
    public YearForm(Ledger ledger, int year)
    {
        this.Year = year;
        var accounts = ledger.AccountsFor(year);
        var before = ledger.Before(year);
        this.Groups = [.. Enum.GetValues<AccountKind>().Select(kind => new KindGroup(kind, accounts
            .Where(account => account.Kind == kind)
            .Select(account => new BalanceRow(account, account.Name, ledger.Find(year, account), before is { } known ? ledger.Find(known, account) : null))
            .DefaultIfEmpty(new BalanceRow(null, kind is AccountKind.Bank or AccountKind.Investments ? string.Empty : Money.NameOf(kind), null, null))))];
    }

    public int Year { get; }

    public IReadOnlyList<KindGroup> Groups { get; }

    public BalanceRow? FirstUnreadable => this.Groups.SelectMany(group => group.Rows).FirstOrDefault(row => !row.IsReadable);

    // Leaves alone what cannot be read, and what another device added in the meantime.
    public Ledger WriteInto(Ledger ledger)
    {
        foreach (var group in this.Groups)
        {
            foreach (var row in group.Rows.Where(row => row.IsReadable))
            {
                ledger = this.Write(ledger, group, row);
            }
        }

        return ledger;
    }

    // A new row may bring back an account of other years, but two rows are never the same account.
    private static string FreeName(Ledger ledger, KindGroup group, BalanceRow row, string wanted)
    {
        bool IsTaken(string name) => group.Rows.Any(other => other != row && other.Known?.Name == name)
            || (row.Known is not null && ledger.Has(new Account(group.Kind, name)));

        return IsTaken(wanted) ? Enumerable.Range(2, int.MaxValue - 2).Select(number => $"{wanted} {number}").First(name => !IsTaken(name)) : wanted;
    }

    private Ledger Write(Ledger ledger, KindGroup group, BalanceRow row)
    {
        if (row.Known is null && row.IsEmpty)
        {
            return ledger;
        }

        var name = row.Name.ReplaceLineEndings(" ").Trim() is { Length: > 0 } given ? given : Money.NameOf(group.Kind);
        if (row.Known?.Name != name)
        {
            name = FreeName(ledger, group, row, name);
            ledger = row.Known is { } known ? ledger.Rename(known, name) : ledger;
            row.Known = new Account(group.Kind, name);
            row.Name = name;
        }

        return ledger.Set(this.Year, row.Known, Amount.Read(row.Amount));
    }
}
