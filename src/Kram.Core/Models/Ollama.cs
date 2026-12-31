using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace Kram.Core.Models;

// Talks only to this computer.
public sealed class Ollama(HttpClient http)
{
    private const int Port = 11434;
    private const int ContextLength = 8192;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, RespectNullableAnnotations = true, TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

    public static HttpClient CreateHttp() =>
        new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false }) { BaseAddress = new UriBuilder(Uri.UriSchemeHttp, IPAddress.Loopback.ToString(), Port).Uri, Timeout = TimeSpan.FromMinutes(5) };

    // Leaves out models that Ollama only passes on to a computer on the internet.
    public async Task<IReadOnlyList<LocalModel>> ListAsync(CancellationToken cancellation)
    {
        var list = await SendAsync(() => http.GetFromJsonAsync<ModelList>("api/tags", Json, cancellation)).ConfigureAwait(false);
        return [.. list.Models.Where(model => string.IsNullOrEmpty(model.RemoteHost)).Select(model => new LocalModel(model.Name, model.Can("completion"), model.Can("embedding")))];
    }

    public async Task<T> AskAsync<T>(string model, string task, string content, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["model"] = model,
            ["messages"] = new JsonArray(Say("system", task), Say("user", content)),
            ["format"] = Json.GetJsonSchemaAsNode(typeof(T), new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true }),
            ["think"] = false,
            ["stream"] = false,
            ["options"] = new JsonObject { ["num_ctx"] = ContextLength, ["temperature"] = 0.2 },
        };
        var answer = await this.PostAsync<ChatAnswer>("api/chat", request, cancellation).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize<T>(answer.Message.Content, Json) ?? throw new ModelException("The answer was empty.");
        }
        catch (JsonException exception)
        {
            throw new ModelException("The answer could not be read.", exception);
        }
    }

    public async Task<IReadOnlyList<float[]>> MeasureAsync(string model, IReadOnlyList<string> texts, CancellationToken cancellation)
    {
        var request = new JsonObject { ["model"] = model, ["input"] = new JsonArray([.. texts.Select(text => JsonValue.Create(text))]), ["truncate"] = true };
        var answer = await this.PostAsync<Measures>("api/embed", request, cancellation).ConfigureAwait(false);
        return answer.Embeddings;
    }

    private static JsonObject Say(string role, string content) => new() { ["role"] = role, ["content"] = content };

    private static async Task<T> SendAsync<T>(Func<Task<T?>> send)
    {
        try
        {
            return await send().ConfigureAwait(false) ?? throw new ModelException("The answer was empty.");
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

    private Task<T> PostAsync<T>(string path, JsonObject request, CancellationToken cancellation) => SendAsync(async () =>
    {
        using var response = await http.PostAsJsonAsync(path, request, cancellation).ConfigureAwait(false);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<T>(Json, cancellation).ConfigureAwait(false)
            : throw new ModelException(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));
    });

    private sealed record ModelList(IReadOnlyList<ModelEntry> Models);

    private sealed record ModelEntry(string Name, string? RemoteHost, IReadOnlyList<string>? Capabilities)
    {
        public bool Can(string capability) => this.Capabilities?.Contains(capability) == true;
    }

    private sealed record ChatAnswer(ChatMessage Message);

    private sealed record ChatMessage(string Content);

    private sealed record Measures(IReadOnlyList<float[]> Embeddings);
}
