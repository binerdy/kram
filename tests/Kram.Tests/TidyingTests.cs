using Kram.Core.Links;
using Kram.Core.Models;
using Kram.Core.Notes;
using Kram.Core.Tidying;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class TidyingTests : IDisposable
{
    private static readonly Note[] Notes =
    [
        new() { Id = "red-herring", Name = "Red herring", Text = "A fallacy that distracts from the question." },
        new() { Id = "sourdough", Name = "Sourdough", Text = "Let the dough rest over night, then bake the bread." },
        new() { Id = "mitosis", Name = "Mitosis", Text = "A cell divides into two." },
    ];

    private readonly TestDisk disk = new();
    private readonly FakeOllama ollama = new();

    public void Dispose()
    {
        this.disk.Dispose();
        this.ollama.Dispose();
    }

    [Fact]
    public async Task Words_alone_find_a_similar_note()
    {
        var close = await new WordComparer().FindCloseAsync(new Note { Name = "Distraction", Text = "Common fallacies distract from questions." }, Notes, CancellationToken.None);

        Assert.Equal("red-herring", close[0].Note.Id);
        Assert.DoesNotContain(close, other => other.Note.Id == "mitosis");
    }

    [Fact]
    public async Task Meaning_finds_a_similar_note_in_another_language()
    {
        var comparer = new MeaningComparer(this.ollama.Open(), "measurer", this.disk.Folder("meanings"));

        var close = await comparer.FindCloseAsync(new Note { Name = "Brot", Text = "Der Teig muss ruhen." }, Notes, CancellationToken.None);

        Assert.Equal("sourdough", Assert.Single(close).Note.Id);
    }

    [Fact]
    public async Task A_note_is_measured_again_only_after_it_changed()
    {
        var draft = new Note { Name = "Brot" };
        await new MeaningComparer(this.ollama.Open(), "measurer", this.disk.Folder("meanings")).FindCloseAsync(draft, Notes, CancellationToken.None);
        var before = this.ollama.Measured;

        var reopened = new MeaningComparer(this.ollama.Open(), "measurer", this.disk.Folder("meanings"));
        await reopened.FindCloseAsync(draft, [Notes[0] with { Text = "Changed." }, Notes[1], Notes[2]], CancellationToken.None);

        Assert.Equal(4, before);
        Assert.Equal(before + 2, this.ollama.Measured);
    }

    [Fact]
    public async Task Models_on_the_internet_are_not_offered()
    {
        var models = await this.ollama.Open().ListAsync(CancellationToken.None);

        Assert.Equal([new LocalModel("writer:4b", Writes: true, Compares: false), new LocalModel("measurer", Writes: false, Compares: true)], models);
    }

    [Fact]
    public async Task Only_possible_links_are_proposed()
    {
        this.ollama.Answer = """{"links":[{"number":1,"relation":"Related","reason":"Both distract."},{"number":2,"relation":"PartOf","reason":"x"},{"number":9,"relation":"Related","reason":"x"}]}""";
        Note[] notes = [Notes[0], Notes[1] with { Links = [new Link(LinkKind.PartOf, "mitosis", "Mitosis")] }, Notes[2]];

        var ideas = await new LinkAdviser(this.ollama.Open(), "writer:4b").SuggestAsync(notes[2], [notes[0], notes[1]], new LinkWeb(notes), CancellationToken.None);

        Assert.Equal(new LinkIdea(notes[0], LinkKind.Related, "Both distract"), Assert.Single(ideas));
    }

    [Fact]
    public async Task A_found_thought_must_really_stand_in_the_text()
    {
        this.ollama.Answer = """{"thoughts":[{"name":"Rest","passage":"let the dough rest"},{"name":"Invented","passage":"never written"}]}""";

        var found = await new ThoughtFinder(this.ollama.Open(), "writer:4b").FindAsync(Notes[1], CancellationToken.None);

        Assert.Equal("Rest", Assert.Single(found).Name);
    }

    [Fact]
    public async Task An_unreadable_answer_is_a_problem_of_the_model()
    {
        this.ollama.Answer = "Sure! Here are your links:";

        await Assert.ThrowsAsync<ModelException>(() => new ThoughtFinder(this.ollama.Open(), "writer:4b").FindAsync(Notes[1], CancellationToken.None));
    }
}
