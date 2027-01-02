using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Notes;
using Kram.Core.Finances;
using Kram.Core.Foundation.Texts;

namespace Kram.App.Finances;

// The balances that stand in a note, year by year, and the form to write them down.
public sealed partial class NoteFinances(NoteReader reader) : NotePart
{
    private const int YearsBack = 60;

    private string? shown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHere), nameof(IsEmpty), nameof(Rows), nameof(Chart), nameof(HasChart), nameof(Title), nameof(Wealth), nameof(Change), nameof(Missing))]
    public partial Ledger? Ledger { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReading))]
    public partial YearForm? Form { get; private set; }

    [ObservableProperty]
    public partial Option<int>? Year { get; set; }

    public IReadOnlyList<Option<int>> Years { get; } =
        [.. Enumerable.Range(0, YearsBack).Select(back => reader.Workspace.Open.Plan.Today.Year - back).Select(year => new Option<int>($"{year}", year))];

    public bool IsHere => this.Ledger is not null;

    public bool IsReading => this.Form is null;

    public bool IsEmpty => this.Ledger?.Years.Count is null or 0;

    public IReadOnlyList<YearRow> Rows => this.Ledger is { } ledger ? [.. ledger.Years.Reverse().Select(year => Describe(ledger, year))] : [];

    public WealthChart? Chart => this.Ledger is { } ledger ? WealthChart.Draw(ledger, this.Rows) : null;

    public bool HasChart => this.Chart is not null;

    public string Title => this.IsEmpty ? string.Empty : Texts.Format("finance.wealth", $"{this.Newest}");

    public string Wealth => this.IsEmpty ? string.Empty : Money.Print(this.Ledger!.WealthIn(this.Newest));

    public string Change => !this.IsEmpty && this.Ledger!.Before(this.Newest) is { } before
        ? Texts.Format("finance.since", Money.PrintChange(this.Ledger.WealthIn(this.Newest), this.Ledger.WealthIn(before)), $"{before}")
        : string.Empty;

    public string Missing => !this.IsEmpty && this.Ledger!.MissingIn(this.Newest) is { Count: > 0 } missing
        ? Texts.Format("finance.missing", string.Join(", ", missing.Select(account => account.Name)))
        : string.Empty;

    private int Newest => this.Ledger!.Years[^1];

    public override void Renew()
    {
        var text = FencedText.Find(reader.Note.Text, FinanceExtra.Language).FirstOrDefault();
        if (text != this.shown)
        {
            this.shown = text;
            this.Ledger = text is null ? null : Ledger.Read(text);
            this.Form = text is null ? null : this.Form;
        }
    }

    public override void Save()
    {
        if (this.Form is not { } form || this.Ledger is not { } ledger)
        {
            return;
        }

        var text = form.WriteInto(ledger).Print();
        if (text != ledger.Print())
        {
            reader.Keep(reader.Note with { Text = FencedText.Replace(reader.Note.Text, FinanceExtra.Language, text) });
        }
    }

    private static YearRow Describe(Ledger ledger, int year)
    {
        var parts = ledger.In(year).GroupBy(balance => balance.Account.Kind).Select(kind => Money.PrintPart(kind.Key, kind.Sum(balance => balance.Amount)));
        var change = ledger.Before(year) is { } before ? Money.PrintChange(ledger.WealthIn(year), ledger.WealthIn(before)) : string.Empty;
        return new YearRow(year, Money.Print(ledger.WealthIn(year)), change, string.Join(" · ", parts));
    }

    partial void OnYearChanged(Option<int>? value)
    {
        if (value is not null && this.Form?.Year != value.Value)
        {
            this.Write(value.Value);
        }
    }

    // The last year that is over, and after that the years before.
    [RelayCommand]
    private void AddYear()
    {
        var last = reader.Workspace.Open.Plan.Today.Year - 1;
        this.Write(this.IsEmpty || this.Newest < last ? last : this.Ledger!.Years[0] - 1);
    }

    [RelayCommand]
    private void Write(int year)
    {
        this.Save();
        this.Form = new YearForm(this.Ledger!, year);
        this.Year = this.Years.FirstOrDefault(option => option.Value == year);
    }

    [RelayCommand]
    private void Finish()
    {
        if (this.Form?.FirstUnreadable is { } row)
        {
            reader.Workspace.Activity.Warn(Texts.Format("finance.unreadable", row.Amount));
            return;
        }

        this.Save();
        this.Form = null;
        this.Year = null;
    }
}
