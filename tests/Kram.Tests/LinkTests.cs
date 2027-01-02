using Kram.Core.Links;
using Kram.Core.Notes;

namespace Kram.Tests;

public sealed class LinkTests
{
    private static readonly Note Logic = new() { Id = "logic", Name = "Logic" };
    private static readonly Note Fallacies = new() { Id = "fallacies", Name = "Fallacies", Links = [new Link(LinkKind.PartOf, "logic", "Logic")] };
    private static readonly Note RedHerring = new() { Id = "red-herring", Name = "Red herring", Text = "Unlike [relevance](relevance.md).", Links = [new Link(LinkKind.PartOf, "fallacies", "Fallacies"), new Link(LinkKind.BuildsOn, "argument", "Argument", "it is one")] };
    private static readonly Note Argument = new() { Id = "argument", Name = "Argument" };
    private static readonly Note Relevance = new() { Id = "relevance", Name = "Relevance" };
    private static readonly Note Lonely = new() { Id = "lonely", Name = "Lonely", Links = [new Link(LinkKind.Related, "deleted", "Gone")] };

    private static readonly LinkWeb Web = new([Logic, Fallacies, RedHerring, Argument, Relevance, Lonely]);

    [Fact]
    public void A_link_is_seen_from_both_sides()
    {
        Assert.Equal([("Argument", Side.BuildsOn, "it is one"), ("Fallacies", Side.PartOf, string.Empty), ("Relevance", Side.Related, string.Empty)], Web.Around("red-herring").Select(Describe));
        Assert.Equal([("Red herring", Side.BasisFor, "it is one")], Web.Around("argument").Select(Describe));
        Assert.Equal([("Red herring", Side.Related, string.Empty)], Web.Around("relevance").Select(Describe));
    }

    [Fact]
    public void A_note_named_as_the_source_lists_everything_learned_there()
    {
        var web = new LinkWeb([new Note { Id = "book", Name = "Book" }, new Note { Id = "thought", Name = "Thought", Text = "Source: [Book](book.md), page 12\n\nSee [the book](book.md)." }]);

        Assert.Equal([("Book", Side.ComesFrom, string.Empty)], web.Around("thought").Select(Describe));
        Assert.Equal([("Thought", Side.LearnedHere, string.Empty)], web.Around("book").Select(Describe));
    }

    [Fact]
    public void Part_of_links_alone_make_topics_and_fields()
    {
        Assert.Equal(["Fallacies", "Logic"], Web.Topics.Select(note => note.Name));
        Assert.Equal(["Logic"], Web.Fields.Select(note => note.Name));
        Assert.Equal(["Lonely"], Web.Unlinked.Select(note => note.Name));
        Assert.Equal(["fallacies", "red-herring"], Web.Beneath("logic").Order());
    }

    [Fact]
    public void Nothing_can_be_a_part_of_its_own_parts()
    {
        Assert.True(Web.WouldCircle("logic", LinkKind.PartOf, "red-herring"));
        Assert.True(Web.WouldCircle("argument", LinkKind.BuildsOn, "red-herring"));
        Assert.True(Web.WouldCircle("logic", LinkKind.PartOf, "logic"));
        Assert.False(Web.WouldCircle("red-herring", LinkKind.PartOf, "logic"));
        Assert.False(Web.WouldCircle("logic", LinkKind.Related, "red-herring"));
    }

    [Fact]
    public void A_circle_made_on_two_devices_does_not_hang_kram()
    {
        var web = new LinkWeb([new Note { Id = "a", Links = [new Link(LinkKind.PartOf, "b", "b")] }, new Note { Id = "b", Links = [new Link(LinkKind.PartOf, "a", "a")] }]);

        Assert.Equal(["b"], web.Beneath("a"));
    }

    private static (string Name, Side Side, string Reason) Describe(Neighbour neighbour) => (neighbour.Note.Name, neighbour.Side, neighbour.Reason);
}
