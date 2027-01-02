using System.Globalization;
using Kram.Core.Finances;
using Kram.Core.Foundation.Merging;
using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;

namespace Kram.Tests;

public sealed class FinanceTests
{
    private const string Written = "2024;Bank;10000.50;UBS\n2024;PensionFund;50000;Pensionskasse\n2024;Pillar3a;4000;Mobiliar\n2025;Bank;15000;UBS\n2025;PensionFund;56000;Pensionskasse";

    private static readonly Account Ubs = new(AccountKind.Bank, "UBS");

    [Theory]
    [InlineData("12'345.50", "12345.50")]
    [InlineData("12’345", "12345")]
    [InlineData("12 345,5", "12345.5")]
    [InlineData("12.345,50", "12345.50")]
    [InlineData("12,345.50", "12345.50")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("12.345", "12345")]
    [InlineData("-300", "-300")]
    [InlineData("−1’000", "-1000")]
    [InlineData("0", "0")]
    [InlineData(" Fr.  12'345.60 ", "12345.60")]
    [InlineData("CHF 2'200.00", "2200")]
    public void An_amount_can_be_written_in_many_ways(string text, string expected) => Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), Amount.Read(text));

    [Theory]
    [InlineData("")]
    [InlineData("about 500")]
    [InlineData("Fr.")]
    [InlineData("Keine Lücken")]
    [InlineData("12-5")]
    public void What_is_no_amount_is_not_guessed(string text) => Assert.Null(Amount.Read(text));

    [Fact]
    public void All_accounts_together_are_the_wealth()
    {
        var ledger = Ledger.Read(Written);

        Assert.Equal([2024, 2025], ledger.Years);
        Assert.Equal(64000.50m, ledger.WealthIn(2024));
        Assert.Equal(71000m, ledger.WealthIn(2025));
        Assert.Equal(["Mobiliar"], ledger.MissingIn(2025).Select(account => account.Name));
        Assert.Equal(Written, ledger.Print());
    }

    [Fact]
    public void A_closed_account_is_not_asked_for_again()
    {
        var ledger = Ledger.Read("2024;Bank;100;UBS").Set(2025, Ubs, 0);

        Assert.Empty(ledger.MissingIn(2026));
        Assert.Empty(ledger.AccountsFor(2026));
        Assert.Equal([Ubs], ledger.AccountsFor(2023));
    }

    [Fact]
    public void A_line_nobody_understands_stays()
    {
        var ledger = Ledger.Read("2024;Bank;100;UBS\n2024;Gold;5;Ring\nhello").Set(2025, Ubs, 200);

        Assert.Equal("2024;Bank;100;UBS\n2025;Bank;200;UBS\n2024;Gold;5;Ring\nhello", ledger.Print());
    }

    [Fact]
    public void Two_devices_can_fill_in_different_accounts()
    {
        var before = Ledger.Read(Written);
        static string Note(Ledger ledger) => $"Mine.\n\n{FencedText.Print("finance", ledger.Print())}\n\nEnd.";

        var merged = TextMerge.Combine(Note(before), Note(before.Set(2024, Ubs, 11000)), Note(before.Set(2025, new Account(AccountKind.Pillar3a, "Mobiliar"), 410000)));

        Assert.False(merged.IsConflict);
        var ledger = Ledger.Read(FencedText.Find(merged.Mine, "finance").Single());
        Assert.Equal((11000m, 410000m), (ledger.Find(2024, Ubs), ledger.Find(2025, new Account(AccountKind.Pillar3a, "Mobiliar"))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("2024;Bank;100;UBS")]
    public void Only_the_numbers_of_the_note_change(string before)
    {
        var text = $"Above\n\n{FencedText.Print("finance", before)}\n\nBelow";

        var changed = FencedText.Replace(text, "finance", "2025;Bank;7;$1");

        Assert.Equal("Above\n\n```finance\n2025;Bank;7;$1\n```\n\nBelow", changed);
    }

    [Fact]
    public void An_AI_never_sees_the_numbers() =>
        Assert.Equal("My money.", new Note { Text = $"My money.\n\n{FencedText.Print("finance", Written)}" }.Words);
}
