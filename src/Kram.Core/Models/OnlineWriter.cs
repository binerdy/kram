namespace Kram.Core.Models;

public sealed class OnlineWriter(HttpClient http, ModelService service) : IModelWriter
{
    private readonly ModelTalk talk = new(http, service);

    public Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation) => this.talk.AskAsync<T>(task, content, cancellation);

    // Asks the way Kram always does, but sends nothing the person wrote.
    public Task CheckAsync(CancellationToken cancellation) => this.AskAsync<Greeting>("Answer with one word.", "Are you there?", cancellation);

    private sealed record Greeting(string Answer);
}
