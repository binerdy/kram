namespace Kram.Core.Models;

// Starts a model when it is needed, answers one question after the other, and frees the memory after a while.
internal sealed class ModelSlot : IDisposable
{
    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim oneAtATime = new(1);
    private readonly Func<CancellationToken, Task<IModelServer>> start;
    private readonly ITimer idle;
    private IModelServer? server;

    public ModelSlot(Func<CancellationToken, Task<IModelServer>> start, TimeProvider time)
    {
        this.start = start;
        this.idle = time.CreateTimer(_ => this.StopIfIdle(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public async Task<T> UseAsync<T>(Func<HttpClient, Task<T>> work, CancellationToken cancellation)
    {
        await this.oneAtATime.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            if (this.server is not { IsRunning: true })
            {
                this.server?.Dispose();
                this.server = null;
                this.server = await this.start(cancellation).ConfigureAwait(false);
            }

            return await work(this.server.Http).ConfigureAwait(false);
        }
        finally
        {
            this.idle.Change(IdleTime, Timeout.InfiniteTimeSpan);
            this.oneAtATime.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellation)
    {
        await this.oneAtATime.WaitAsync(cancellation).ConfigureAwait(false);
        this.StopAndRelease();
    }

    // Does not wait for an answer that is still being written, because then the app is closing.
    public void Dispose()
    {
        this.idle.Dispose();
        this.server?.Dispose();
        this.oneAtATime.Dispose();
    }

    private void StopIfIdle()
    {
        if (this.oneAtATime.Wait(TimeSpan.Zero))
        {
            this.StopAndRelease();
        }
    }

    private void StopAndRelease()
    {
        this.server?.Dispose();
        this.server = null;
        this.oneAtATime.Release();
    }
}
