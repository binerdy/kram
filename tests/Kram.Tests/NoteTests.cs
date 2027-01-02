using System.Text;
using Kram.Core.Notes;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class NoteTests : IDisposable
{
    private readonly TestDisk disk = new();

    public void Dispose() => this.disk.Dispose();

    [Fact]
    public void A_note_comes_back_as_it_was_written()
    {
        var note = this.disk.OpenNotebook().Save(new Note
        {
            Name = "Sein und Zeit",
            Kind = NoteKind.Source,
            Description = "What it means: to be",
            Text = "Dasein.\n\n## Links\n\nA chapter of my own, no links.",
            Source = new SourceDetails("Buch", "Heidegger", "1927"),
            Links = [new Link(LinkKind.Related, "being-2p8x", "Being [and] nothing", "both ask, what is")],
        });

        var read = this.disk.OpenNotebook().Find(note.Id)!;

        Assert.Equal((note.Name, note.Kind, note.Description, note.Text, note.Source, note.Created), (read.Name, read.Kind, read.Description, read.Text, read.Source, read.Created));
        Assert.Equal(note.Links, read.Links);
    }

    [Fact]
    public void A_note_is_plain_markdown_that_makes_sense_without_kram()
    {
        var note = new Note
        {
            Id = "red-herring-7k3m",
            Name = "Red herring",
            Text = "An argument that distracts.",
            Links = [new Link(LinkKind.PartOf, "informal-fallacies-2p8x", "Informal fallacies"), new Link(LinkKind.Related, "straw-man-3c6r", "Straw man", "both avoid the argument")],
        };

        Assert.EndsWith(
            """
            # Red herring

            An argument that distracts.

            ## Links

            - part of: [Informal fallacies](informal-fallacies-2p8x.md)
            - related: [Straw man](straw-man-3c6r.md), because both avoid the argument

            """.ReplaceLineEndings("\n"),
            NoteMarkdown.Print(note),
            StringComparison.Ordinal);
    }

    // Otherwise the first sync with a new version would take every old note for a changed one.
    [Theory]
    [InlineData("kind: thought\n")]
    [InlineData("kind: source\nmedium: Book\nauthor: Irving Copi\nyear: 1953\n")]
    [InlineData("kind: source\n")]
    public void A_note_from_an_older_version_stays_letter_by_letter(string facts)
    {
        var text = $"---\n{facts}created: 2026-12-31T10:00:00Z\nchanged: 2027-01-01T10:00:00Z\n---\n\n# Logic\n\nA text.\n";

        Assert.Equal(text, NoteMarkdown.Print(NoteMarkdown.Read("logic-1", text)));
    }

    [Theory]
    [InlineData("Formal fallacies", "formal-fallacies-")]
    [InlineData("Über Größe", "ueber-groesse-")]
    [InlineData("Café: C#?", "cafe-c-")]
    [InlineData("道", "note-")]
    public void An_id_is_readable(string name, string start) =>
        Assert.StartsWith(start, this.disk.OpenNotebook().Save(new Note { Name = name }).Id, StringComparison.Ordinal);

    [Fact]
    public void A_new_name_changes_neither_the_id_nor_the_links_to_it()
    {
        var notebook = this.disk.OpenNotebook();
        var fallacies = notebook.Save(new Note { Name = "Formal fallacies" });
        var logic = notebook.Save(new Note { Name = "Logic", Text = $"See {LinkMarkdown.Print("Formal fallacies", fallacies.Id)}." });

        var renamed = notebook.Save(fallacies.Rename("Errors of form"));

        Assert.Equal(fallacies.Id, renamed.Id);
        Assert.Equal(["Formal fallacies"], renamed.FormerNames);
        Assert.Equal(logic, this.disk.OpenNotebook().Find(logic.Id)! with { Links = logic.Links, FormerNames = logic.FormerNames });
        Assert.DoesNotContain("Errors of form", renamed.Rename("Formal fallacies").Rename("Errors of form").FormerNames);
    }

    [Fact]
    public void Two_notes_may_have_the_same_name()
    {
        var notebook = this.disk.OpenNotebook();

        Assert.NotEqual(notebook.Save(new Note { Name = "Set" }).Id, notebook.Save(new Note { Name = "Set" }).Id);
    }

    [Fact]
    public void Nothing_readable_reaches_the_disk()
    {
        this.disk.OpenNotebook().Save(new Note { Name = "Secret druid recipe", Text = "Mistletoe" });

        var file = Assert.Single(Directory.GetFiles(this.disk.Path, "*", SearchOption.AllDirectories));

        Assert.DoesNotContain("druid", file, StringComparison.OrdinalIgnoreCase);
        var content = Encoding.UTF8.GetString(File.ReadAllBytes(file));
        Assert.DoesNotContain("druid", content, StringComparison.Ordinal);
        Assert.DoesNotContain("Mistletoe", content, StringComparison.Ordinal);
    }

    [Fact]
    public void A_damaged_file_does_not_keep_the_others_shut()
    {
        var notebook = this.disk.OpenNotebook();
        notebook.Save(new Note { Name = "One" });
        var file = Directory.GetFiles(this.disk.Path, "*", SearchOption.AllDirectories)[0];
        notebook.Save(new Note { Name = "Two" });
        var bytes = File.ReadAllBytes(file);
        bytes[^1] ^= 1;
        File.WriteAllBytes(file, bytes);

        var folder = this.disk.Folder("notes");

        Assert.StartsWith("two-", Assert.Single(folder.ReadAll()).Name, StringComparison.Ordinal);
        Assert.Equal(1, folder.Damaged);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Joined_notes_keep_every_text_and_every_link()
    {
        var notebook = this.disk.OpenNotebook();
        var logic = notebook.Save(new Note { Name = "Logic" });
        var old = notebook.Save(new Note { Name = "Red herring", Text = "Old.", Kind = NoteKind.Principle });
        var copy = notebook.Save(new Note { Name = "Distraction", Text = "New.", Kind = NoteKind.Question, Description = "Leads away.", Links = [new Link(LinkKind.PartOf, logic.Id, "Logic"), new Link(LinkKind.Related, old.Id, "Red herring")] });
        var other = notebook.Save(new Note { Name = "Debate", Text = $"Watch for {LinkMarkdown.Print("distraction", copy.Id)}.", Links = [new Link(LinkKind.BuildsOn, copy.Id, "Distraction")] });

        notebook.Join(copy.Id, old.Id);

        var reopened = this.disk.OpenNotebook();
        Assert.Null(reopened.Find(copy.Id));
        Assert.Equal("Old.\n\nNew.", reopened.Find(old.Id)!.Text);
        Assert.Equal((NoteKind.Principle, "Leads away."), (reopened.Find(old.Id)!.Kind, reopened.Find(old.Id)!.Description));
        Assert.Equal(logic.Id, Assert.Single(reopened.Find(old.Id)!.Links).To);
        Assert.Equal(old.Id, Assert.Single(reopened.Find(other.Id)!.Links).To);
        Assert.Equal([old.Id], LinkMarkdown.MentionedIn(reopened.Find(other.Id)!.Text));
    }
}
