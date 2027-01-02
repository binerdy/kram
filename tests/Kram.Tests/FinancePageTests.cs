using Avalonia;
using Avalonia.Styling;
using Kram.App.Extras;
using Kram.App.Finances;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Finances;
using Kram.Core.Foundation.Texts;
using Kram.Tests.Support;
using static Kram.Tests.Support.Stage;

namespace Kram.Tests;

[Collection(nameof(Stage))]
public sealed class FinancePageTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-finance-").FullName;
    private readonly TestClock clock = new();
    private readonly FakeLlama llama = new();
    private readonly HttpClient http = new();

    private static IExtra Finance => BuiltInExtras.All.Single(extra => extra.Id == "finance");

    public void Dispose()
    {
        Texts.IsOnPhone = false;
        this.llama.Dispose();
        this.http.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Theory]
    [InlineData("en", true, 1280, 1000)]
    [InlineData("de", false, 390, 780)]
    public Task Year_by_year_the_wealth_builds_up(string language, bool isDark, int width, int height) => Run(() =>
    {
        Texts.Use(language);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        Texts.IsOnPhone = width < 640;
        using var workspace = new Workspace(new TestPlatform(this.folder, "kram-finance", Texts.IsOnPhone), new ChosenFolder(Path.Combine(this.folder, "chosen")), this.llama.Open(Path.Combine(this.folder, "models"), this.clock), this.http, this.clock);
        Begin(workspace);
        workspace.Open.Extras.Set(Finance, isOn: true);
        workspace.ShowNotes();
        var window = Show(workspace, width, height);
        var last = workspace.Open.Plan.Today.Year - 1;
        Save(window, $"finance-{language}-00-button");

        ((NotesPage)workspace.Navigator.Current!).StartExtraCommand.Execute(Finance);
        var page = FinancesIn(workspace);
        Save(window, $"finance-{language}-01-empty");
        page.AddYearCommand.Execute(null);
        Assert.Equal(last, page.Year!.Value);
        window.Height = 1100;
        Save(window, $"finance-{language}-02-first-year");
        Fill(page, AccountKind.Bank, 0, "UBS", "48'200.50");
        Group(page, AccountKind.Bank).AddCommand.Execute(null);
        Fill(page, AccountKind.Bank, 1, "UBS", "12000");
        Fill(page, AccountKind.Investments, 0, "Swissquote", "65000");
        Fill(page, AccountKind.PensionFund, 0, null, "156000");
        Fill(page, AccountKind.Pillar3a, 0, null, "a lot");
        page.FinishCommand.Execute(null);
        Assert.False(page.IsReading);
        Fill(page, AccountKind.Pillar3a, 0, null, "42000");
        page.FinishCommand.Execute(null);
        Assert.True(page.IsReading);
        Assert.Equal(323200.50m, page.Ledger!.WealthIn(last));
        Assert.NotNull(page.Ledger.Find(last, new Account(AccountKind.Bank, "UBS 2")));

        for (var back = 1; back <= 5; back++)
        {
            page.AddYearCommand.Execute(null);
            Assert.Equal(last - back, page.Year.Value);
            Assert.Equal(back == 1 ? 2 : 1, Group(page, AccountKind.Bank).Rows.Count);
            Fill(page, AccountKind.Bank, 0, "UBS", $"{48000 - (back * (back == 3 ? 9000 : 5000))}");
            Fill(page, AccountKind.Investments, 0, "Swissquote", $"{65000 - (back * 11000)}");
            Fill(page, AccountKind.PensionFund, 0, null, $"{156000 - (back * 17000)}");
            Fill(page, AccountKind.Pillar3a, 0, null, $"{42000 - (back * 7000)}");
            page.FinishCommand.Execute(null);
        }

        workspace.Activity.CloseNotice();
        Save(window, $"finance-{language}-03-years");
        Assert.Equal(6, page.Rows.Count);
        Assert.True(page.HasChart);

        page.WriteCommand.Execute(last);
        Fill(page, AccountKind.Bank, 1, "Neon", "13000");
        Save(window, $"finance-{language}-04-change");
        page.Year = page.Years.Single(year => year.Value == last - 1);
        Assert.Equal(13000, page.Ledger.Find(last, new Account(AccountKind.Bank, "Neon")));
        Group(page, AccountKind.Bank).AddCommand.Execute(null);
        Fill(page, AccountKind.Bank, 1, "Neon", "9000");
        workspace.ShowNotes();

        ((NotesPage)workspace.Navigator.Current).StartExtraCommand.Execute(Finance);
        var later = FinancesIn(workspace);
        var note = Assert.Single(workspace.Open.Notebook.All);
        Assert.Equal(9000, later.Ledger!.Find(last - 1, new Account(AccountKind.Bank, "Neon")));
        Assert.DoesNotContain("9000", note.Words, StringComparison.Ordinal);
        Assert.Contains("9000", FencedText.Find(note.Text, FinanceExtra.Language).Single(), StringComparison.Ordinal);
        window.Close();
        return Task.CompletedTask;
    });

    private static NoteFinances FinancesIn(Workspace workspace) => Assert.IsType<NoteFinances>(Assert.Single(ReaderIn(workspace).Parts));

    private static KindGroup Group(NoteFinances page, AccountKind kind) => page.Form!.Groups.Single(group => group.Kind == kind);

    private static void Fill(NoteFinances page, AccountKind kind, int place, string? name, string amount)
    {
        var row = Group(page, kind).Rows[place];
        row.Name = name ?? row.Name;
        row.Amount = amount;
    }
}
