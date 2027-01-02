namespace Kram.App.Foundation;

public interface IUpdater
{
    bool CanUpdate { get; }

    // Only looks, without downloading the app.
    Task<string?> FindAsync(CancellationToken cancellation);

    // Returns the version that is ready to be installed, or null if there is nothing newer.
    Task<string?> PrepareAsync(CancellationToken cancellation);

    void InstallAndRestart();
}
