using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kram.Core.Models;

namespace Kram.Tests.Support;

// Answers like llama.cpp and the places it is downloaded from, without a model. Meaning is faked with a small dictionary of topics.
internal sealed class FakeLlama : HttpMessageHandler, IModelRunner
{
    private static readonly string[][] Topics = [["fallacy", "fehlschluss", "ablenkung", "distracts"], ["bread", "brot", "teig", "dough"], ["cell", "zelle"]];

    private readonly Dictionary<string, byte[]> downloads = [];

    public FakeLlama() => this.Catalog = new ModelCatalog("b1", this.Offer("program.zip", CreateProgram()), [this.OfferModel("small"), this.OfferModel("medium"), this.OfferModel("large")], this.OfferModel("comparer"));

    public ModelCatalog Catalog { get; }

    public string Answer { get; set; } = "{}";

    public int Measured { get; private set; }

    public List<string> Requested { get; } = [];

    public List<FakeServer> Servers { get; } = [];

    public void Spoil(LocalModel model) => this.downloads[model.File.Address] = new byte[model.File.Size];

    public byte[] ContentOf(LocalModel model) => this.downloads[model.File.Address];

    public ModelFolder Folder(string path, params string[] others) => new(path, new HttpClient(this, disposeHandler: false), this.Catalog, others);

    public LlamaCpp Open(string path, TimeProvider time) => new(this.Folder(path), this, time);

    public async Task<LlamaCpp> SetUpAsync(string path, TimeProvider time)
    {
        var llama = this.Open(path, time);
        await llama.SetUpAsync(this.Catalog.Writers[1], _ => { }, CancellationToken.None);
        return llama;
    }

    public Task<IModelServer> StartAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        Assert.True(File.Exists(program));
        var server = new FakeServer(new HttpClient(this, disposeHandler: false) { BaseAddress = new Uri("http://llama.test", UriKind.Absolute) }, arguments);
        this.Servers.Add(server);
        return Task.FromResult<IModelServer>(server);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var content = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
        return request.RequestUri!.AbsolutePath switch
        {
            "/v1/chat/completions" => Reply(new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = this.Answer } }) }),
            "/v1/embeddings" => Reply(new JsonObject { ["data"] = new JsonArray([.. content!["input"]!.AsArray().Select((text, index) => new JsonObject { ["index"] = index, ["embedding"] = this.Measure((string)text!) }).Reverse()]) }),
            _ => this.Send(request),
        };
    }

    private static byte[] CreateProgram()
    {
        using var content = new MemoryStream();
        using (var archive = new ZipArchive(content, ZipArchiveMode.Create))
        {
            archive.CreateEntry("llama-server.exe");
        }

        return content.ToArray();
    }

    private static HttpResponseMessage Reply(JsonObject answer) => new(HttpStatusCode.OK) { Content = new StringContent(answer.ToJsonString(), Encoding.UTF8, "application/json") };

    private HttpResponseMessage Send(HttpRequestMessage request)
    {
        var start = (int)(request.Headers.Range?.Ranges.Single().From ?? 0);
        this.Requested.Add($"{Path.GetFileName(request.RequestUri!.AbsolutePath)} from {start}");
        return new HttpResponseMessage(start > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new ByteArrayContent(this.downloads[request.RequestUri.AbsoluteUri][start..]) };
    }

    private LocalModel OfferModel(string name) => new(name, name, this.Offer($"{name}.gguf", Encoding.UTF8.GetBytes($"All that the {name} model knows")));

    private CheckedFile Offer(string name, byte[] content)
    {
        var address = $"https://models.test/{name}";
        this.downloads[address] = content;
        return new CheckedFile(address, Convert.ToHexStringLower(SHA256.HashData(content)), content.Length);
    }

    private JsonNode? Measure(string text)
    {
        this.Measured++;
        return JsonSerializer.SerializeToNode(Topics.Select(topic => topic.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)) ? 1f : 0.05f).ToArray());
    }
}
