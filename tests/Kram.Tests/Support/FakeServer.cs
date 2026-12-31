using Kram.Core.Models;

namespace Kram.Tests.Support;

internal sealed class FakeServer(HttpClient http, IReadOnlyList<string> arguments) : IModelServer
{
    public HttpClient Http => http;

    public IReadOnlyList<string> Arguments => arguments;

    public bool IsRunning { get; private set; } = true;

    public void Dispose()
    {
        this.IsRunning = false;
        http.Dispose();
    }
}
