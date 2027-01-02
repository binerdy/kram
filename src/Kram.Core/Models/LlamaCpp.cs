namespace Kram.Core.Models;

// The AI on this computer. One model writes, another one compares; each runs only while it is needed.
public sealed class LlamaCpp : IModelWriter, IDisposable
{
    private const string ContextLength = "8192";

    private static readonly string[] Always = ["--ctx-size", ContextLength, "--parallel", "1", "--no-webui", "--offline"];

    // Gemma goes on thinking for half a minute if only the first of the two is set.
    private static readonly string[] ForWriting = ["--reasoning", "off", "--reasoning-budget", "0"];

    // On the processor, so the graphics card stays free for the model that writes.
    private static readonly string[] ForComparing = ["--embeddings", "--batch-size", ContextLength, "--ubatch-size", ContextLength, "--gpu-layers", "0"];

    private readonly ModelSlot writing;
    private readonly ModelSlot comparing;

    public LlamaCpp(ModelFolder folder, IModelRunner runner, TimeProvider time)
    {
        ModelSlot Prepare(Func<LocalModel?> model, string[] arguments) => new(
            cancellation => model() is { } chosen
                ? runner.StartAsync(folder.Program, ["--model", folder.PathOf(chosen), .. Always, .. arguments], cancellation)
                : throw new ModelException(ModelProblem.DidNotStart),
            time);

        this.Folder = folder;
        this.writing = Prepare(() => folder.Writer, ForWriting);
        this.comparing = Prepare(() => folder.Comparer, ForComparing);
    }

    public ModelFolder Folder { get; }

    public async Task SetUpAsync(LocalModel writer, Action<double> progress, CancellationToken cancellation)
    {
        await this.Folder.LoadAsync(writer, progress, cancellation).ConfigureAwait(false);
        await this.StopAsync(cancellation).ConfigureAwait(false);
        this.Folder.KeepOnly(writer);
    }

    public async Task RemoveAsync(CancellationToken cancellation)
    {
        await this.StopAsync(cancellation).ConfigureAwait(false);
        this.Folder.KeepOnly(null);
    }

    public Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation) =>
        this.writing.UseAsync(http => new ModelTalk(http).AskAsync<T>(task, content, cancellation), cancellation);

    public Task<IReadOnlyList<float[]>> MeasureAsync(IReadOnlyList<string> texts, CancellationToken cancellation) =>
        this.comparing.UseAsync(http => new ModelTalk(http).MeasureAsync(texts, cancellation), cancellation);

    public void Dispose()
    {
        this.writing.Dispose();
        this.comparing.Dispose();
    }

    private async Task StopAsync(CancellationToken cancellation)
    {
        await this.writing.StopAsync(cancellation).ConfigureAwait(false);
        await this.comparing.StopAsync(cancellation).ConfigureAwait(false);
    }
}
