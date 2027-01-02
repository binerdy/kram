using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.Core.Finances;

namespace Kram.App.Finances;

public sealed partial class KindGroup(AccountKind kind, IEnumerable<BalanceRow> rows)
{
    public AccountKind Kind => kind;

    public string Name => Money.NameOf(kind);

    public string Example => Texts.Get(kind == AccountKind.Investments ? "finance.investmentName" : "finance.accountName");

    public ObservableCollection<BalanceRow> Rows { get; } = [.. rows];

    [RelayCommand]
    private void Add() => this.Rows.Add(new BalanceRow(null, string.Empty, null, null));
}
