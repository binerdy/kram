using System.Text.RegularExpressions;
using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.App.Notes;
using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed partial class TextTests
{
    [Fact]
    public void Both_languages_say_the_same_things()
    {
        var english = Texts.Load("en");
        var german = Texts.Load("de");

        Assert.Equal(english.Keys.Order(), german.Keys.Order());
        Assert.All(english, text => Assert.Equal(Gaps(text.Value), Gaps(german[text.Key])));
    }

    [Fact]
    public void Every_text_a_view_shows_exists()
    {
        var known = Texts.Load("en");
        var used = Directory.GetFiles(Path.Combine(Repository.Folder, "src"), "*.axaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(Repository.Folder, "src"), "*.cs", SearchOption.AllDirectories))
            .SelectMany(file => KeyPattern().Matches(File.ReadAllText(file)))
            .Select(match => match.Groups["key"].Value)
            .ToHashSet();

        Assert.True(used.Count > 50);
        Assert.DoesNotContain(used, key => !known.ContainsKey(key));
    }

    [Fact]
    public void One_card_is_not_called_cards()
    {
        Texts.Use("en");

        Assert.Equal(("1 card", "2 cards"), (Texts.Format("cards.count", 1), Texts.Format("cards.count", 2)));
    }

    [Fact]
    public void Markdown_becomes_blocks()
    {
        var blocks = MarkdownReader.Read("# Title\nOne **bold** and *soft* `x * y`.\nStill one, 2 * 3 * 4.\n\n- a\n  - b\n2. c\n> said\n```\n# no title\n```");

        Assert.Equal([BlockKind.Heading, BlockKind.Paragraph, BlockKind.Item, BlockKind.Item, BlockKind.Item, BlockKind.Quote, BlockKind.Code], blocks.Select(block => block.Kind));
        Assert.Equal(
            [new Piece("One "), new Piece("bold", IsBold: true), new Piece(" and "), new Piece("soft", IsItalic: true), new Piece(" "), new Piece("x * y", IsCode: true), new Piece(".\nStill one, 2 * 3 * 4.")],
            blocks[1].Pieces);
        Assert.Equal((1, "2."), (blocks[3].Level, blocks[4].Mark));
        Assert.Equal("# no title", blocks[6].Pieces[0].Text);
    }

    [Fact]
    public void A_link_with_a_former_name_shows_the_new_one()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        var note = notebook.Save(new Note { Name = "Formal fallacies" });
        notebook.Save(note.Rename("Errors of form"));
        var text = $"{LinkMarkdown.Print("Formal fallacies", note.Id)}, {LinkMarkdown.Print("these mistakes", note.Id)}, [gone](gone-2345.md), [web](https://kram.example/a.md)";

        var pieces = LinkWords.Resolve(MarkdownReader.Read(text), notebook)[0].Pieces;

        Assert.Equal(["Formal fallacies (Errors of form)", ", ", "these mistakes", ", ", "gone", ", ", "web"], pieces.Select(piece => piece.Text));
        Assert.Equal([$"{note.Id}.md", $"{note.Id}.md", string.Empty, "https://kram.example/a.md"], pieces.Where((_, index) => index % 2 == 0).Select(piece => piece.Target));
    }

    [Fact]
    public void Two_brackets_offer_notes_and_write_the_link()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        var herring = notebook.Save(new Note { Name = "Red herring" });
        var picker = PickerFor(notebook);

        picker.Follow("See [[red her and more", 13);
        Assert.Equal(["Red herring", "New note “red her”"], picker.Choices.Select(choice => choice.Name));
        var (text, caret) = picker.Insert("See [[red her and more");

        Assert.Equal($"See [Red herring]({herring.Id}.md) and more", text);
        Assert.Equal(text.Length - " and more".Length, caret);
        picker.Follow(text, caret);
        Assert.False(picker.IsOpen);
    }

    [Theory]
    [InlineData("@red", true)]
    [InlineData("See @red her", true)]
    [InlineData("(@red", true)]
    [InlineData("See me@red", false)]
    [InlineData("https://example.com/@red", false)]
    [InlineData("See @ red", false)]
    [InlineData("See @red\nher", false)]
    [InlineData("See @[Red herring](red.md) red", false)]
    public void An_at_sign_offers_notes_unless_it_belongs_to_an_address(string text, bool isOpen)
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        var herring = notebook.Save(new Note { Name = "Red herring" });
        var picker = PickerFor(notebook);

        picker.Follow(text, text.Length);

        Assert.Equal(isOpen, picker.IsOpen);
        if (isOpen)
        {
            Assert.Equal($"{text[..text.IndexOf('@', StringComparison.Ordinal)]}[Red herring]({herring.Id}.md)", picker.Insert(text).Text);
        }
    }

    [Fact]
    public void After_an_at_sign_a_new_note_is_offered_but_never_chosen_by_itself()
    {
        using var disk = new TestDisk();
        var picker = PickerFor(disk.OpenNotebook());

        picker.Follow("@Straw man", 10);
        Assert.Null(picker.Chosen);
        picker.Move(1);
        Assert.Equal("New note “Straw man”", picker.Chosen?.Name);

        picker.Follow("@Straw man, they said", 21);
        Assert.False(picker.IsOpen);
    }

    [Theory]
    [InlineData("Source: book, Logic, Copi, 1953", "book, Logic, Copi, 1953")]
    [InlineData("A thought.\r\n  quelle:  Buch \r\nMore.", "Buch")]
    [InlineData("Source: one\nSources: two", "one|two")]
    [InlineData("The source: nobody knows.\nSource:\nOpen source: yes", "")]
    public void A_line_of_its_own_tells_the_source(string text, string expected) =>
        Assert.Equal(expected, string.Join('|', SourceLine.ReadAll(text)));

    [Fact]
    public void A_book_that_has_no_note_yet_is_chosen_at_once_in_the_line_of_the_source()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        var picker = PickerFor(notebook);

        picker.Follow("Text\nSource: @Logic", 19);
        picker.Insert("Text\nSource: @Logic");

        Assert.Equal("Logic", Assert.Single(notebook.All).Name);
    }

    [Fact]
    public void A_dismissed_picker_stays_closed_until_the_next_sign()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        notebook.Save(new Note { Name = "Red herring" });
        var picker = PickerFor(notebook);

        picker.Follow("@r", 2);
        picker.Dismiss();
        picker.Follow("@re", 3);
        Assert.False(picker.IsOpen);

        picker.Follow("@re @r", 6);
        Assert.True(picker.IsOpen);
    }

    [Fact]
    public void A_link_to_a_note_that_does_not_exist_yet_creates_it()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        var picker = PickerFor(notebook);

        picker.Follow("[[Straw man", 11);
        picker.Insert("[[Straw man");

        Assert.Equal("Straw man", Assert.Single(notebook.All).Name);
    }

    [Theory]
    [InlineData("#ex", "#exam|#next-week")]
    [InlineData("See #E", "#exam|#next-week")]
    [InlineData("See #", "#exam|#next-week")]
    [InlineData("See #exam", "")]
    [InlineData("See #new", "")]
    [InlineData("See # ex", "")]
    [InlineData("C#ex", "")]
    [InlineData("https://example.com/#ex", "")]
    [InlineData("See @Straw #ex", "#exam|#next-week")]
    public void A_hash_offers_the_tags_used_so_far(string text, string expected)
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        notebook.Save(new Note { Name = "One", Text = "#exam #next-week" });
        notebook.Save(new Note { Name = "Two", Text = "#exam" });
        var picker = PickerFor(notebook);

        picker.Follow(text, text.Length);

        Assert.Equal(expected, string.Join('|', picker.Choices.Select(choice => choice.Name)));
    }

    [Fact]
    public void A_chosen_tag_leaves_one_space_behind_it()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();
        notebook.Save(new Note { Name = "One", Text = "#exam" });
        var picker = PickerFor(notebook);

        picker.Follow("See #ex and", 7);

        Assert.Equal(("See #exam and", 10), picker.Insert("See #ex and"));
    }

    [Theory]
    [InlineData("#exam and #Exam, (#logic/basics)", "exam|logic/basics")]
    [InlineData("# Title\n#2026-exam\n- #über", "2026-exam|über")]
    [InlineData("We are #1. C#, a#b, https://a.example/#part", "")]
    [InlineData("`#code` [see #this](a-1.md)\n```\n#include\n```\n#after", "after")]
    public void Tags_are_words_with_a_hash_in_front(string text, string expected) =>
        Assert.Equal(expected, string.Join('|', HashTag.ReadAll(text)));

    [Theory]
    [InlineData("See https://example.com/a_(b)?c=1.", "https://example.com/a_(b)?c=1")]
    [InlineData("(https://example.com/a), more", "https://example.com/a")]
    [InlineData("Source: book, http://example.com/a#part", "http://example.com/a#part")]
    [InlineData("[web](https://example.com)", "https://example.com")]
    [InlineData("Read for the #exam.", "#exam")]
    [InlineData("`https://example.com` http://", "")]
    public void Addresses_and_tags_lead_somewhere(string text, string expected) =>
        Assert.Equal(expected, string.Concat(MarkdownReader.Read(text)[0].Pieces.Select(piece => piece.Target)));

    [Fact]
    public void A_long_text_is_cut_between_paragraphs()
    {
        Assert.Equal(["aaaa\n\nbb", "cccccc"], TextPieces.Cut("aaaa\n\nbb\n\ncccccc", 9));
        Assert.Equal(["aaaaa", "aa"], TextPieces.Cut("aaaaaaa", 5));
        Assert.Empty(TextPieces.Cut(string.Empty, 5));
    }

    private static Picker PickerFor(Notebook notebook) =>
        new(before => TagOffers.Find(notebook, before, string.Empty), before => LinkOffers.Find(notebook, before, string.Empty));

    private static IEnumerable<string> Gaps(string text) => GapPattern().Matches(text).Select(match => match.Value).Order();

    [GeneratedRegex(@"\{\d\}")]
    private static partial Regex GapPattern();

    [GeneratedRegex(@"(?:\{f:Text |Texts\.(?:Get|Format)\(""|RunAsync\(\s*"")(?<key>[A-Za-z.]+)[}""]")]
    private static partial Regex KeyPattern();
}
