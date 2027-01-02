using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Kram.App.Foundation;
using Kram.App.Updating;
using Kram.Core.Updates;
using Velopack;
using Velopack.Sources;

namespace Kram.Desktop;

// Velopack only ever sees files whose signatures have been checked before.
internal sealed class DesktopUpdater : IUpdater
{
    private readonly UpdateFinder finder = ReleaseSource.CreateFinder();
    private readonly string folder = Path.Combine(DesktopFolders.Data, "updates");
    private (UpdateManager Manager, VelopackAsset Asset)? ready;

    public bool CanUpdate { get; } = new UpdateManager(new SimpleFileSource(new DirectoryInfo(DesktopFolders.Data))).IsInstalled;

    private static string PackageListName => PackageList.NameFor(OperatingSystem.IsWindows() ? "win" : "linux");

    public async Task<string?> FindAsync(CancellationToken cancellation) => (await this.FindReleaseAsync(cancellation))?.Version;

    public async Task<string?> PrepareAsync(CancellationToken cancellation)
    {
        if (await this.FindReleaseAsync(cancellation) is not { } release)
        {
            return null;
        }

        await this.DownloadAsync(release, cancellation);
        var manager = new UpdateManager(new SimpleFileSource(new DirectoryInfo(this.folder)));
        if (await manager.CheckForUpdatesAsync() is not { } update)
        {
            return null;
        }

        await manager.DownloadUpdatesAsync(update, cancelToken: cancellation);
        this.ready = (manager, update.TargetFullRelease);
        return release.Version;
    }

    // Kram closes the usual way instead of being ended by Velopack, so nothing written is lost and no helper keeps running.
    public void InstallAndRestart()
    {
        if (this.ready is var (manager, asset) && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            manager.WaitExitThenApplyUpdates(asset);
            desktop.Shutdown();
        }
    }

    private async Task DownloadAsync(ReleaseManifest release, CancellationToken cancellation)
    {
        if (Directory.Exists(this.folder))
        {
            Directory.Delete(this.folder, recursive: true);
        }

        await this.finder.DownloadAsync(release, PackageListName, this.folder, cancellation);
        foreach (var package in PackageList.Read(await File.ReadAllTextAsync(Path.Combine(this.folder, PackageListName), cancellation)))
        {
            await this.finder.DownloadAsync(release, package, this.folder, cancellation);
        }
    }

    private async Task<ReleaseManifest?> FindReleaseAsync(CancellationToken cancellation) =>
        await this.finder.FindNewerAsync(AppVersion.Installed, cancellation) is { } release && release.Files.Any(file => file.Name == PackageListName)
            ? release
            : null;
}
