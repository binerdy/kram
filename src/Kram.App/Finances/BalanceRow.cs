using CommunityToolkit.Mvvm.ComponentModel;
using Kram.Core.Finances;

namespace Kram.App.Finances;

// One account while a year is written down. Known is null as long as it has no balance anywhere.
public sealed partial class BalanceRow(Account? known, string name, decimal? amount, decimal? before) : ObservableObject
{
    public Account? Known { get; set; } = known;

    [ObservableProperty]
    public partial string Name { get; set; } = name;

    [ObservableProperty]
    public partial string Amount { get; set; } = amount is { } sum ? Money.PrintExactly(sum) : string.Empty;

    // What it held the year before, as an orientation.
    public string Hint => before is { } sum ? Money.PrintExactly(sum) : "0";

    public bool IsEmpty => this.Amount.Trim().Length == 0;

    public bool IsReadable => this.IsEmpty || Core.Finances.Amount.Read(this.Amount) is not null;
}
