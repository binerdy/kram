using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Kram.Core.Models;

namespace Kram.Tests.Support;

// An AI on the internet that works like OpenAI.
internal sealed class FakeService : HttpMessageHandler
{
    public const string Key = "sk-very-secret";

    public static ModelService Access { get; } = new(new Uri("https://ai.test/school/", UriKind.Absolute), "default", Key);

    public string Answer { get; set; } = """{"answer":"Yes"}""";

    public bool IsOffline { get; set; }

    public List<string> Asked { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var content = await request.Content!.ReadAsStringAsync(cancellationToken);
        this.Asked.Add(content);
        if (this.IsOffline)
        {
            throw new HttpRequestException("Offline");
        }

        Assert.Equal("https://ai.test/school/v1/chat/completions", request.RequestUri!.AbsoluteUri);
        Assert.Equal("default", (string?)JsonNode.Parse(content)!["model"]);
        var answer = new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = this.Answer } }) };
        return request.Headers.Authorization?.Parameter == Key
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer.ToJsonString(), Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.Unauthorized);
    }
}
