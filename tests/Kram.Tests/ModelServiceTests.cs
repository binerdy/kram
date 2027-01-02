using Kram.Core.Models;
using Kram.Core.Tidying;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class ModelServiceTests : IAsyncLifetime
{
    private readonly TestDisk disk = new();
    private readonly FakeLlama fake = new() { Answer = """{"name":"from here","passage":""}""" };
    private readonly FakeService service = new() { Answer = """{"name":"from there","passage":""}""" };
    private readonly Problems problems = new();
    private HttpClient? http;
    private LlamaCpp? llama;

    private string Models => Path.Combine(this.disk.Path, "models");

    public async ValueTask InitializeAsync()
    {
        this.http = new HttpClient(this.service);
        this.llama = await this.fake.SetUpAsync(this.Models, this.disk.Clock);
    }

    public ValueTask DisposeAsync()
    {
        this.llama?.Dispose();
        this.http?.Dispose();
        this.service.Dispose();
        this.fake.Dispose();
        this.disk.Dispose();
        return ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData("https://ai.test/school/v1", "https://ai.test/school/")]
    [InlineData(" https://ai.test/school/v1/ ", "https://ai.test/school/")]
    [InlineData("https://ai.test", "https://ai.test/")]
    [InlineData("http://ai.test/v1", null)]
    [InlineData("ai.test", null)]
    public void An_address_works_with_and_without_the_version_but_only_encrypted(string text, string? expected) =>
        Assert.Equal(expected, ModelService.ReadAddress(text)?.AbsoluteUri);

    [Fact]
    public async Task The_service_is_asked_first()
    {
        Assert.Equal("from there", await AskAsync(this.CreateWriter()));

        Assert.Empty(this.fake.Servers);
        Assert.Empty(this.problems.All);
    }

    [Fact]
    public async Task This_computer_takes_over_and_the_service_gets_a_rest()
    {
        var writer = this.CreateWriter();
        this.service.IsOffline = true;

        Assert.Equal("from here", await AskAsync(writer));
        this.service.IsOffline = false;
        Assert.Equal("from here", await AskAsync(writer));
        Assert.Single(this.service.Asked);
        Assert.Equal(ModelProblem.NoAnswer, Assert.Single(this.problems.All).Problem);

        this.disk.Clock.Pass(TimeSpan.FromMinutes(5));
        Assert.Equal("from there", await AskAsync(writer));
    }

    [Fact]
    public async Task This_computer_also_helps_when_the_service_answers_something_else()
    {
        this.service.Answer = "Sure! Here it is:";

        Assert.Equal("from here", await AskAsync(this.CreateWriter()));
    }

    [Fact]
    public async Task Without_a_model_here_the_problem_of_the_service_is_told()
    {
        await this.llama!.RemoveAsync(CancellationToken.None);
        var writer = this.CreateWriter(FakeService.Access with { Key = "old" });

        var problem = await Assert.ThrowsAsync<ModelException>(() => AskAsync(writer));

        Assert.Equal(ModelProblem.KeyRefused, problem.Problem);
    }

    [Fact]
    public async Task Who_cancels_gets_no_answer_from_anyone()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => this.CreateWriter().AskAsync<FoundThought>("Say it.", "Now", cancellation.Token));

        Assert.Empty(this.fake.Servers);
    }

    [Fact]
    public void The_service_is_remembered_but_cannot_be_read_on_the_disk()
    {
        new ServiceFile(this.disk.Folder("service")).Keep(FakeService.Access);

        var file = Assert.Single(Directory.GetFiles(Path.Combine(this.disk.Path, "service")));
        Assert.DoesNotContain(FakeService.Key, File.ReadAllText(file), StringComparison.Ordinal);
        var reopened = new ServiceFile(this.disk.Folder("service"));
        Assert.Equal(FakeService.Access, reopened.Current);

        reopened.Forget();
        Assert.Null(new ServiceFile(this.disk.Folder("service")).Current);
    }

    private static async Task<string> AskAsync(FallbackWriter writer) => (await writer.AskAsync<FoundThought>("Say it.", "Now", CancellationToken.None)).Name;

    private FallbackWriter CreateWriter(ModelService? access = null) => new(new OnlineWriter(this.http!, access ?? FakeService.Access), this.llama!, this.problems, this.disk.Clock);

    private sealed class Problems : IProgress<ModelException>
    {
        public List<ModelException> All { get; } = [];

        public void Report(ModelException value) => this.All.Add(value);
    }
}
