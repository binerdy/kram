namespace Kram.Core.Models;

public sealed class LlamaRunner : IModelRunner
{
    public async Task<IModelServer> StartAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation) =>
        await LlamaServer.StartAsync(program, arguments, cancellation).ConfigureAwait(false);
}
