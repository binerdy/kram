using Kram.Core.Exporting;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class ExportTests : IDisposable
{
    private static readonly DateTimeOffset Morning = new(2027, 1, 1, 8, 0, 0, TimeSpan.FromHours(1));

    private readonly TestDisk disk = new();

    public void Dispose() => this.disk.Dispose();

    [Fact]
    public async Task A_note_says_what_it_is_in_the_open_knowledge_format()
    {
        var note = new Note
        {
            Id = "logic-1",
            Name = "Logic: a \"first\" look",
            Kind = NoteKind.Source,
            Description = "How to think \\ not to fool yourself",
            Text = "Source: book, https://example.com/logic.\n\nA classic for the #exam.",
            FormerNames = ["1984"],
            Created = Morning,
            Changed = Morning.AddHours(1),
        };

        Assert.Equal(
            """
            ---
            type: "Source"
            title: "Logic: a \"first\" look"
            description: "How to think \\ not to fool yourself"
            resource: "https://example.com/logic"
            tags: ["exam"]
            timestamp: 2027-01-01T08:00:00Z
            x-kram-created: 2027-01-01T07:00:00Z
            x-kram-former-names: ["1984"]
            ---

            # Logic: a "first" look

            Source: book, https://example.com/logic.

            A classic for the #exam.

            # Citations

            [1] book, https://example.com/logic.

            """.ReplaceLineEndings("\n"),
            await this.ExportAsync([note], "logic-1.md"));
    }

    [Fact]
    public async Task The_index_leads_to_every_note()
    {
        Note[] notes =
        [
            new() { Id = "b-1", Name = "Straw man" },
            new() { Id = "a-1", Name = "Red herring", Description = "It leads away." },
            new() { Id = "c-1", Name = "Say what you mean", Kind = NoteKind.Principle },
        ];

        Assert.Equal(
            """
            ---
            okf_version: "0.3"
            title: "Kram"
            ---

            # Thoughts

            * [Red herring](a-1.md) - It leads away.
            * [Straw man](b-1.md)

            # Principles

            * [Say what you mean](c-1.md)

            """.ReplaceLineEndings("\n"),
            await this.ExportAsync(notes, "index.md"));
    }

    [Fact]
    public async Task A_flashcard_leads_back_to_its_note()
    {
        var text = await this.ExportAsync([new Note { Id = "a-1", Name = "Menhir" }], "flashcards/card-1.md");

        Assert.StartsWith("---\ntype: \"Flashcard\"\ntitle: \"What?\"\ntimestamp: 2027-01-01T07:00:00Z\n---\n\n## Question\n\nWhat?", text, StringComparison.Ordinal);
        Assert.Contains("(../a-1.md)", text, StringComparison.Ordinal);
    }

    private async Task<string> ExportAsync(IReadOnlyCollection<Note> notes, string file)
    {
        var folder = Path.Combine(this.disk.Path, "export");
        await MarkdownExport.WriteFolderAsync(folder, notes, [new Flashcard("card-1", "a-1", "What?", "A stone", Morning)], [], TestContext.Current.CancellationToken);
        var bytes = await File.ReadAllBytesAsync(Path.Combine(folder, file), TestContext.Current.CancellationToken);

        // Many programs find the header only if it is the very first thing in the file.
        Assert.Equal((byte)'-', bytes[0]);
        return System.Text.Encoding.UTF8.GetString(bytes);
    }
}
