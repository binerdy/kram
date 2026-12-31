namespace Kram.Core.Models;

public interface IModelServer : IDisposable
{
    HttpClient Http { get; }

    bool IsRunning { get; }
}
