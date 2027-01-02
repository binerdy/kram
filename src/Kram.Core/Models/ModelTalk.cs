using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace Kram.Core.Models;

// The language OpenAI began, which llama.cpp and most services speak too.
internal sealed class ModelTalk(HttpClient http, ModelService? service = null)
{
    private const int LongestProblem = 300;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

    public async Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation)
    {
        var schema = Json.GetJsonSchemaAsNode(typeof(T), new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true });
        var request = new JsonObject
        {
            ["messages"] = new JsonArray(Say("system", task), Say("user", content)),
            ["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = new JsonObject { ["name"] = "answer", ["schema"] = schema } },
            ["temperature"] = 0.2,
        };
        var answer = await this.PostAsync<ChatAnswer>("v1/chat/completions", request, cancellation).ConfigureAwait(false);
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
        var answer = await this.PostAsync<Measures>("v1/embeddings", request, cancellation).ConfigureAwait(false);
        return [.. answer.Data.OrderBy(measure => measure.Index).Select(measure => measure.Embedding.ToArray())];
    }

    private static JsonObject Say(string role, string content) => new() { ["role"] = role, ["content"] = content };

    private static async Task<ModelException> ExplainAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return new ModelException(ModelProblem.KeyRefused);
        }

        var text = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
        return new ModelException($"{(int)response.StatusCode} {text[..Math.Min(text.Length, LongestProblem)]}");
    }

    private async Task<T> PostAsync<T>(string path, JsonObject content, CancellationToken cancellation)
    {
        try
        {
            using var request = this.Address(path, content);
            using var response = await http.SendAsync(request, cancellation).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<T>(Json, cancellation).ConfigureAwait(false) ?? throw new ModelException("The answer was empty.")
                : throw await ExplainAsync(response, cancellation).ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new ModelException("The answer could not be read.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new ModelException(ModelProblem.NoAnswer, exception);
        }
        catch (TaskCanceledException exception) when (exception.InnerException is TimeoutException)
        {
            throw new ModelException(ModelProblem.NoAnswer, exception);
        }
    }

    private HttpRequestMessage Address(string path, JsonObject content)
    {
        if (service is null)
        {
            return new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(content) };
        }

        content["model"] = service.Model;
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(service.Address, path)) { Content = JsonContent.Create(content) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", service.Key);
        return request;
    }

    private sealed record ChatAnswer(IReadOnlyList<ChatChoice> Choices);

    private sealed record ChatChoice(ChatMessage Message);

    private sealed record ChatMessage(string Content);

    private sealed record Measures(IReadOnlyList<Measure> Data);

    private sealed record Measure(int Index, ReadOnlyMemory<float> Embedding);
}
