using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace Kram.Core.Models;

// The AI on this computer. One model writes, another one compares; each runs only while it is needed.
public sealed class LlamaCpp : IDisposable
{
    private const string ContextLength = "8192";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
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

    public async Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation)
    {
        var schema = Json.GetJsonSchemaAsNode(typeof(T), new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true });
        var request = new JsonObject
        {
            ["messages"] = new JsonArray(Say("system", task), Say("user", content)),
            ["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = new JsonObject { ["name"] = "answer", ["schema"] = schema } },
            ["temperature"] = 0.2,
        };
        var answer = await PostAsync<ChatAnswer>(this.writing, "v1/chat/completions", request, cancellation).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize<T>(answer.Choices[0].Message.Content, Json) ?? throw new ModelException("The answer was empty.");
        }
        catch (JsonException exception)
        {
            throw new ModelException("The answer could not be read.", exception);
        }
    }

    public async Task<IReadOnlyList<float[]>> MeasureAsync(IReadOnlyList<string> texts, CancellationToken cancellation)
    {
        var request = new JsonObject { ["input"] = new JsonArray([.. texts.Select(text => JsonValue.Create(text))]) };
        var answer = await PostAsync<Measures>(this.comparing, "v1/embeddings", request, cancellation).ConfigureAwait(false);
        return [.. answer.Data.OrderBy(measure => measure.Index).Select(measure => measure.Embedding.ToArray())];
    }

    public void Dispose()
    {
        this.writing.Dispose();
        this.comparing.Dispose();
    }

    private static JsonObject Say(string role, string content) => new() { ["role"] = role, ["content"] = content };

    private static async Task<T> PostAsync<T>(ModelSlot slot, string path, JsonObject request, CancellationToken cancellation)
    {
        try
        {
            return await slot.UseAsync(
                async http =>
                {
                    using var response = await http.PostAsJsonAsync(path, request, cancellation).ConfigureAwait(false);
                    return response.IsSuccessStatusCode
                        ? await response.Content.ReadFromJsonAsync<T>(Json, cancellation).ConfigureAwait(false) ?? throw new ModelException("The answer was empty.")
                        : throw new ModelException(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));
                },
                cancellation).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            throw new ModelException(exception.Message, exception);
        }
        catch (TaskCanceledException exception) when (exception.InnerException is TimeoutException)
        {
            throw new ModelException(exception.InnerException.Message, exception);
        }
    }

    private async Task StopAsync(CancellationToken cancellation)
    {
        await this.writing.StopAsync(cancellation).ConfigureAwait(false);
        await this.comparing.StopAsync(cancellation).ConfigureAwait(false);
    }

    private sealed record ChatAnswer(IReadOnlyList<ChatChoice> Choices);

    private sealed record ChatChoice(ChatMessage Message);

    private sealed record ChatMessage(string Content);

    private sealed record Measures(IReadOnlyList<Measure> Data);

    private sealed record Measure(int Index, ReadOnlyMemory<float> Embedding);
}
