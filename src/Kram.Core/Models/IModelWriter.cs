namespace Kram.Core.Models;

public interface IModelWriter
{
    Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation);
}
