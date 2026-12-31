using Kram.Core.Models;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class ModelTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-models").FullName;
    private readonly FakeLlama fake = new();
    private readonly TestClock clock = new();

    private string Models => Path.Combine(this.folder, "kram");

    private string Elsewhere => Path.Combine(this.folder, "waygate");

    private LocalModel Small => this.fake.Catalog.Writers[0];

    private LocalModel Medium => this.fake.Catalog.Writers[1];

    public void Dispose()
    {
        this.fake.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Fact]
    public async Task Setting_up_loads_the_program_and_both_models()
    {
        var models = this.fake.Folder(this.Models);
        var progress = new List<double>();

        await models.LoadAsync(this.Medium, progress.Add, CancellationToken.None);

        Assert.Equal((this.Medium, this.fake.Catalog.Comparer), (models.Writer, models.Comparer));
        Assert.Equal(0, models.ToDownload(this.Medium));
        Assert.Equal(1, progress[^1]);
        Assert.Equal(progress.Order(), progress);
        Assert.Equal(2, Directory.GetFiles(this.Models).Length);
    }

    [Fact]
    public async Task An_interrupted_download_goes_on_where_it_stopped()
    {
        var models = this.fake.Folder(this.Models);
        Directory.CreateDirectory(this.Models);
        await File.WriteAllBytesAsync($"{models.PathOf(this.Medium)}.part", this.fake.ContentOf(this.Medium)[..7]);

        await models.LoadAsync(this.Medium, _ => { }, CancellationToken.None);

        Assert.Contains("medium.gguf from 7", this.fake.Requested);
        Assert.Equal(this.Medium, models.Writer);
    }

    [Fact]
    public async Task A_swapped_file_is_thrown_away()
    {
        var models = this.fake.Folder(this.Models);
        this.fake.Spoil(this.Medium);

        var problem = await Assert.ThrowsAsync<ModelException>(() => models.LoadAsync(this.Medium, _ => { }, CancellationToken.None));

        Assert.Equal(ModelProblem.WrongFile, problem.Problem);
        Assert.Null(models.Writer);
        Assert.DoesNotContain(Directory.GetFiles(this.Models), file => file.Contains("medium", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_model_of_another_app_is_shared_and_stays_when_that_app_deletes_it()
    {
        Directory.CreateDirectory(this.Elsewhere);
        var byName = Path.Combine(this.Elsewhere, "medium.gguf");
        await File.WriteAllBytesAsync(byName, this.fake.ContentOf(this.Medium));
        await File.WriteAllBytesAsync(Path.Combine(this.Elsewhere, $"sha256-{this.fake.Catalog.Comparer.File.Sha256}"), this.fake.ContentOf(this.fake.Catalog.Comparer));
        var models = this.fake.Folder(this.Models, this.Elsewhere);
        Assert.Equal(this.fake.Catalog.Program.Size, models.ToDownload(this.Medium));

        await models.LoadAsync(this.Medium, _ => { }, CancellationToken.None);
        File.Delete(byName);

        Assert.Equal("program.zip from 0", Assert.Single(this.fake.Requested));
        Assert.Equal(this.fake.ContentOf(this.Medium), await File.ReadAllBytesAsync(models.PathOf(this.Medium)));
    }

    [Fact]
    public async Task A_file_that_only_looks_the_same_is_not_shared()
    {
        Directory.CreateDirectory(this.Elsewhere);
        var other = Path.Combine(this.Elsewhere, "medium.gguf");
        await File.WriteAllBytesAsync(other, new byte[this.Medium.File.Size]);
        var models = this.fake.Folder(this.Models, this.Elsewhere);

        await models.LoadAsync(this.Medium, _ => { }, CancellationToken.None);

        Assert.Contains("medium.gguf from 0", this.fake.Requested);
        Assert.Equal(new byte[this.Medium.File.Size], await File.ReadAllBytesAsync(other));
    }

    [Fact]
    public async Task Choosing_another_model_replaces_the_one_before()
    {
        using var llama = await this.fake.SetUpAsync(this.Models, this.clock);

        await llama.SetUpAsync(this.Small, _ => { }, CancellationToken.None);
        Assert.Equal(this.Small, llama.Folder.Writer);
        Assert.False(File.Exists(llama.Folder.PathOf(this.Medium)));

        await llama.RemoveAsync(CancellationToken.None);
        Assert.Empty(Directory.GetFileSystemEntries(this.Models));
    }

    [Fact]
    public async Task A_model_runs_only_while_it_is_needed()
    {
        using var llama = await this.fake.SetUpAsync(this.Models, this.clock);
        Assert.Empty(this.fake.Servers);

        await llama.MeasureAsync(["one"], CancellationToken.None);
        this.clock.Pass(TimeSpan.FromMinutes(3));
        await llama.MeasureAsync(["two"], CancellationToken.None);
        this.clock.Pass(TimeSpan.FromMinutes(3));
        Assert.True(Assert.Single(this.fake.Servers).IsRunning);

        this.clock.Pass(TimeSpan.FromMinutes(3));
        Assert.False(this.fake.Servers[0].IsRunning);

        await llama.MeasureAsync(["three"], CancellationToken.None);
        Assert.Equal(2, this.fake.Servers.Count);
    }

    [Fact]
    public async Task Without_a_model_nothing_starts()
    {
        using var llama = this.fake.Open(this.Models, this.clock);

        var problem = await Assert.ThrowsAsync<ModelException>(() => llama.MeasureAsync(["one"], CancellationToken.None));

        Assert.Equal(ModelProblem.DidNotStart, problem.Problem);
    }
}
