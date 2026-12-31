using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kram.Core.Models;

namespace Kram.Tests.Support;

// Answers like Ollama, without a model. Meaning is faked with a small dictionary of topics.
internal sealed class FakeOllama : HttpMessageHandler
{
    private static readonly string[][] Topics = [["fallacy", "fehlschluss", "ablenkung", "distracts"], ["bread", "brot", "teig", "dough"], ["cell", "zelle"]];

    public string Answer { get; set; } = "{}";

    public int Measured { get; private set; }

    public JsonNode? LastRequest { get; private set; }

    public Ollama Open() => new(new HttpClient(this) { BaseAddress = new Uri("http://ollama.test", UriKind.Absolute) });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        this.LastRequest = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
        return request.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Reply("""
                {"models":[
                {"name":"writer:4b","capabilities":["completion","tools"]},
                {"name":"far-away:cloud","remote_host":"https://ollama.com","capabilities":["completion"]},
                {"name":"measurer","capabilities":["embedding"]}]}
                """),
            "/api/chat" => Reply(new JsonObject { ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = this.Answer } }.ToJsonString()),
            "/api/embed" => Reply(new JsonObject { ["embeddings"] = new JsonArray([.. this.LastRequest!["input"]!.AsArray().Select(text => this.Measure((string)text!))]) }.ToJsonString()),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private static HttpResponseMessage Reply(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private JsonNode? Measure(string text)
    {
        this.Measured++;
        return JsonSerializer.SerializeToNode(Topics.Select(topic => topic.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)) ? 1f : 0.05f).ToArray());
    }
}
