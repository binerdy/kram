namespace Kram.Core.Models;

// Asks the service first. If it cannot help, the AI on this computer does.
public sealed class FallbackWriter(IModelWriter service, LlamaCpp llama, IProgress<ModelException> tookOver, TimeProvider time) : IModelWriter
{
    // Otherwise every piece of a long note would wait in vain for a service that is down.
    private static readonly TimeSpan Rest = TimeSpan.FromMinutes(5);

    private DateTimeOffset restsUntil;

    private bool CanTakeOver => llama.Folder.Writer is not null;

    public async Task<T> AskAsync<T>(string task, string content, CancellationToken cancellation)
    {
        if (time.GetUtcNow() >= this.restsUntil || !this.CanTakeOver)
        {
            try
            {
                return await service.AskAsync<T>(task, content, cancellation).ConfigureAwait(false);
            }
            catch (ModelException problem) when (this.CanTakeOver)
            {
                this.restsUntil = time.GetUtcNow() + Rest;
                tookOver.Report(problem);
            }
        }

        return await llama.AskAsync<T>(task, content, cancellation).ConfigureAwait(false);
    }
}
