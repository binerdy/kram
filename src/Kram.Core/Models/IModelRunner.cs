namespace Kram.Core.Models;

public interface IModelRunner
{
    Task<IModelServer> StartAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation);
}
