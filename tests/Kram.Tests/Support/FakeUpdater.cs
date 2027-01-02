using Kram.App.Foundation;

namespace Kram.Tests.Support;

internal sealed class FakeUpdater : IUpdater
{
    public bool CanUpdate => true;

    public string? Newest { get; set; }

    public Exception? Problem { get; set; }

    public int Searches { get; private set; }

    public bool IsInstalled { get; private set; }

    public Task<string?> FindAsync(CancellationToken cancellation)
    {
        this.Searches++;
        return this.Problem is { } problem ? Task.FromException<string?>(problem) : Task.FromResult(this.Newest);
    }

    public Task<string?> PrepareAsync(CancellationToken cancellation) => this.FindAsync(cancellation);

    public void InstallAndRestart() => this.IsInstalled = true;
}
