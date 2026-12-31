using Kram.Core.Remembering;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class RememberingTests : IDisposable
{
    private readonly TestDisk disk = new();

    public void Dispose() => this.disk.Dispose();

    [Fact]
    public void A_card_comes_back_as_it_was_written()
    {
        var card = this.disk.OpenCards().Add("red-herring", new CardDraft("What does it do?\nIn one word.", "Distract"));

        Assert.Equal(card, Assert.Single(this.disk.OpenCards().All));
    }

    [Fact]
    public void A_known_card_comes_back_later_and_later_but_at_least_twice_a_year()
    {
        var (plan, card) = this.PlanWithOneCard();
        var intervals = new List<int>();
        for (var round = 0; round < 8; round++)
        {
            plan.Answer(card, Answer.Good);
            intervals.Add(plan.ProgressOf(card)!.Interval);
            this.disk.Clock.PassDays(intervals[^1]);
        }

        Assert.Equal([2, 5, 12, 30, 75, 180, 180, 180], intervals);
    }

    [Fact]
    public void A_forgotten_card_stays_for_today_and_then_starts_over_with_less()
    {
        var (plan, card) = this.PlanWithOneCard();
        foreach (var _ in Enumerable.Range(0, 4))
        {
            plan.Answer(card, Answer.Good);
            this.disk.Clock.PassDays(plan.ProgressOf(card)!.Interval);
        }

        plan.Answer(card, Answer.NotKnown);
        Assert.Equal(plan.Today, plan.ProgressOf(card)!.Due);
        plan.Answer(card, Answer.Good);

        Assert.Equal(9, plan.ProgressOf(card)!.Interval);
    }

    [Fact]
    public void Practising_twice_on_the_same_day_does_not_count_double()
    {
        var (plan, card) = this.PlanWithOneCard();
        plan.Answer(card, Answer.Good);
        plan.Answer(card, Answer.Good);
        plan.Answer(card, Answer.Easy);

        Assert.Equal(2, plan.ProgressOf(card)!.Interval);
    }

    [Fact]
    public void A_daily_limit_holds_and_the_most_forgotten_cards_come_first()
    {
        var cards = this.disk.OpenCards();
        var plan = new StudyPlan(cards, this.disk.OpenAnswers(), this.disk.Clock);
        var strong = cards.Add("n", new CardDraft("strong", "x"));
        plan.Answer(strong, Answer.Easy);
        var weak = cards.Add("n", new CardDraft("weak", "x"));
        plan.Answer(weak, Answer.Hard);
        foreach (var number in Enumerable.Range(0, 10))
        {
            cards.Add("n", new CardDraft($"new {number}", "x"));
        }

        this.disk.Clock.PassDays(10);

        var today = plan.ForToday(6);
        Assert.Equal(["weak", "strong"], today.Take(2).Select(card => card.Question));
        Assert.Equal(4, today.Count);

        foreach (var card in today)
        {
            plan.Answer(card, Answer.Good);
        }

        Assert.Empty(plan.ForToday(6));
        Assert.Equal(["weak"], plan.ForToday(1).Concat(today.Take(1)).Select(card => card.Question));
    }

    [Fact]
    public void Answers_from_two_devices_come_together()
    {
        var card = this.disk.OpenCards().Add("n", new CardDraft("q", "a"));
        this.disk.OpenAnswers("desk").Add(new GivenAnswer(card.Id, Answer.Good, this.disk.Clock.GetUtcNow()));
        this.disk.Clock.PassDays(2);
        this.disk.OpenAnswers("phone").Add(new GivenAnswer(card.Id, Answer.Good, this.disk.Clock.GetUtcNow()));

        Assert.Equal(2, this.disk.OpenAnswers().ByCard[card.Id].Count());
        Assert.Equal(2, Directory.GetFiles(Path.Combine(this.disk.Path, "answers")).Length + Directory.GetFiles(Path.Combine(this.disk.Path, "cards")).Length - 1);
    }

    [Fact]
    public void The_reminder_knows_a_number_and_nothing_else()
    {
        var (plan, card) = this.PlanWithOneCard();
        plan.Answer(card, Answer.Good);
        var path = Path.Combine(this.disk.Path, "waiting.json");

        plan.Forecast(30).Write(path);

        var waiting = WaitingCards.Read(path);
        Assert.Equal((0, 1), (waiting.CountOn(plan.Today), waiting.CountOn(plan.Today.AddDays(2))));
        Assert.DoesNotContain(card.Id, File.ReadAllText(path), StringComparison.Ordinal);
        Assert.Equal(0, WaitingCards.Read(path + ".missing").CountOn(plan.Today));
    }

    [Fact]
    public void The_reminder_counts_like_the_app()
    {
        var cards = this.disk.OpenCards();
        var plan = new StudyPlan(cards, this.disk.OpenAnswers(), this.disk.Clock);
        for (var number = 0; number < 20; number++)
        {
            cards.Add("red-herring", new CardDraft($"Question {number}", "Answer"));
        }

        var waiting = plan.Forecast(30);

        Assert.Equal((10, 10), (waiting.CountOn(plan.Today), waiting.CountOn(plan.Today.AddDays(1))));
        Assert.Equal(plan.ForToday(30).Count, waiting.CountOn(plan.Today));
    }

    private (StudyPlan Plan, Flashcard Card) PlanWithOneCard()
    {
        var cards = this.disk.OpenCards();
        return (new StudyPlan(cards, this.disk.OpenAnswers(), this.disk.Clock), cards.Add("red-herring", new CardDraft("What does it do?", "Distract")));
    }
}
