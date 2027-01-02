using Kram.Core.Foundation.Merging;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class MergingTests
{
    private static readonly DateTimeOffset Morning = new(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("A. B. C.", "A. B. C. New.", "A. B. C.", "A. B. C. New.")]
    [InlineData("A. B. C.", "X. B. C.", "A. B. Y.", "X. B. Y.")]
    [InlineData("A\nB\nC", "A\nB\nC\nend", "start\nA\nB\nC", "start\nA\nB\nC\nend")]
    [InlineData("A. B. C.", "A. C.", "A. B. C. D.", "A. C. D.")]
    [InlineData("A. B. C.", "A. X. C.", "A. X. C.", "A. X. C.")]
    [InlineData("A. B. C. D.", "A. X. C. D.", "A. B. Y. D.", "A. X. Y. D.")]
    [InlineData("", "", "Something.", "Something.")]
    [InlineData("A.", "", "A.", "")]
    public void Changes_in_different_places_are_put_together(string before, string mine, string theirs, string expected)
    {
        var merged = TextMerge.Combine(before, mine, theirs);
        Assert.False(merged.IsConflict);
        Assert.Equal(expected, merged.Mine);
        Assert.Equal(expected, merged.Theirs);
    }

    [Theory]
    [InlineData("A. B. C. D. E.", "A. X. C. D. E.", "A. Y. C. D. Z.", "A. X. C. D. Z.", "A. Y. C. D. Z.")]
    [InlineData("A. B. C. D. E.", "A. X. Y. D. E.", "A. B. Z. D. W.", "A. X. Y. D. W.", "A. X. Z. D. W.")]
    [InlineData("A. B.", "X. B.", "Y. B. C.", "X. B. C.", "Y. B. C.")]
    [InlineData("A.", "A. Mine.", "A. Theirs.", "A. Mine.", "A. Theirs.")]
    [InlineData("A. B.", "A.", "A. Changed.", "A.", "A. Changed.")]
    public void A_change_in_the_same_place_is_a_conflict_and_everything_else_still_fits(string before, string mine, string theirs, string withMine, string withTheirs) =>
        Assert.Equal(new MergedText(withMine, withTheirs, IsConflict: true), TextMerge.Combine(before, mine, theirs));

    [Fact]
    public void No_sentence_gets_lost_whatever_two_devices_do()
    {
        for (var seed = 0u; seed < 3000; seed++)
        {
            var dice = new Dice(seed);
            var before = Enumerable.Range(0, dice.Roll(8)).Select(number => $"Old {number}").ToList();
            var (mine, theirs) = (Edit(before, "Mine", dice), Edit(before, "Theirs", dice));

            var merged = TextMerge.Combine(Print(before), Print(mine), Print(theirs));

            Assert.All(mine.Except(before), sentence => Assert.Contains(sentence, merged.Mine, StringComparison.Ordinal));
            Assert.All(theirs.Except(before), sentence => Assert.Contains(sentence, merged.Theirs, StringComparison.Ordinal));
            Assert.Equal(merged.IsConflict, merged.Mine != merged.Theirs);
            var both = TextComparison.KeepBoth(merged.Mine, merged.Theirs);
            Assert.All(mine.Concat(theirs).Except(before), sentence => Assert.Contains(sentence, both, StringComparison.Ordinal));
        }

        static string Print(IEnumerable<string> sentences) => string.Join(' ', sentences.Select(sentence => $"{sentence}."));
    }

    [Fact]
    public void Each_device_may_change_another_part_of_a_note()
    {
        var before = new Note { Id = "a-1", Name = "Menhir", Text = "A stone.", Links = [new Link(LinkKind.PartOf, "stones-1", "Stones")], Changed = Morning };
        var mine = before.Rename("Standing stone") with { Kind = NoteKind.Principle, Changed = Morning.AddHours(2) };
        var theirs = before.LinkTo(new Link(LinkKind.Related, "dolmen-1", "Dolmen")).Unlink(before.Links[0]) with { Text = "A tall stone.", Description = "Old and tall.", Changed = Morning.AddHours(1) };

        var (notes, isConflict) = NoteMerge.Combine(before, mine, theirs);

        Assert.False(isConflict);
        Assert.Equal("Standing stone", notes.Mine.Name);
        Assert.Equal((NoteKind.Principle, "Old and tall."), (notes.Mine.Kind, notes.Mine.Description));
        Assert.Equal(["Menhir"], notes.Mine.FormerNames);
        Assert.Equal("A tall stone.", notes.Mine.Text);
        Assert.Equal("dolmen-1", Assert.Single(notes.Mine.Links).To);
        Assert.Equal(Morning.AddHours(2), notes.Mine.Changed);
    }

    [Fact]
    public void Two_different_descriptions_are_for_the_person_to_decide()
    {
        var before = new Note { Id = "a-1", Name = "Menhir", Text = "A stone." };

        var (notes, isConflict) = NoteMerge.Combine(before, before with { Description = "Tall." }, before with { Description = "Old." });

        Assert.True(isConflict);
        Assert.Equal(("Tall.", "Old."), (notes.Mine.Description, notes.Theirs.Description));
    }

    [Fact]
    public void Keeping_both_versions_repeats_only_what_differs()
    {
        var one = new Note { Id = "a-1", Name = "Menhir", Text = "A stone. It stands. In Brittany." };
        var other = one with { Name = "Long stone", Text = "A stone. It is tall. In Brittany.", Links = [new Link(LinkKind.PartOf, "stones-1", "Stones")] };

        var both = NoteMerge.KeepBoth(one, other);

        Assert.Equal("A stone. It stands. It is tall. In Brittany.", both.Text);
        Assert.Equal("Menhir", both.Name);
        Assert.Equal(["Long stone"], both.FormerNames);
        Assert.Single(both.Links);
    }

    [Fact]
    public void Two_versions_next_to_each_other_show_where_they_differ()
    {
        var (one, other) = TextComparison.Mark("A. B. C.", "A. X. C.");
        Assert.Equal([new TextPart("A. ", false), new TextPart("B.", true), new TextPart(" C.", false)], one);
        Assert.Equal([new TextPart("A. ", false), new TextPart("X.", true), new TextPart(" C.", false)], other);
    }

    [Fact]
    public void Of_two_changes_to_a_card_the_later_one_counts_and_the_rest_fits_together()
    {
        var before = new Flashcard("card-1", "a-1", "What?", "A stone", Morning);
        var mine = before with { Question = "What is it?", Checked = Morning.AddHours(1) };
        var theirs = before with { Question = "What is a menhir?", Solution = "A standing stone", Checked = Morning.AddHours(2) };
        Assert.Equal(theirs, CardMerge.Combine(before, mine, theirs));
        Assert.Equal(theirs with { Question = "What is it?" }, CardMerge.Combine(before, mine, theirs with { Question = "What?" }));
    }

    private static List<string> Edit(List<string> before, string writer, Dice dice)
    {
        var text = before.ToList();
        for (var change = 0; change < dice.Roll(4); change++)
        {
            var place = dice.Roll(text.Count + 1);
            if (place < text.Count && dice.Roll(3) > 0)
            {
                text.RemoveAt(place);
            }

            if (dice.Roll(3) > 0)
            {
                text.Insert(place, $"{writer} {change}");
            }
        }

        return text;
    }
}
