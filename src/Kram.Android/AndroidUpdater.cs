using Android.Content;
using Kram.App.Foundation;
using Kram.App.Updating;
using Kram.Core.Updates;

namespace Kram.Android;

// Android checks its own signature on top of ours before it replaces the app.
internal sealed class AndroidUpdater(Application application) : IUpdater
{
    private readonly UpdateFinder finder = ReleaseSource.CreateFinder();
    private string? ready;

    public bool CanUpdate => this.finder.CanUpdate;

    public async Task<string?> FindAsync(CancellationToken cancellation) => (await this.FindReleaseAsync(cancellation))?.Release.Version;

    public async Task<string?> PrepareAsync(CancellationToken cancellation)
    {
        if (await this.FindReleaseAsync(cancellation) is not var (release, package))
        {
            return null;
        }

        await this.finder.DownloadAsync(release, package, SharedFiles.FolderOf(application), cancellation);
        this.ready = SharedFiles.PathOf(application, package);
        return release.Version;
    }

    public void InstallAndRestart()
    {
        if (this.ready is null)
        {
            return;
        }

        using var intent = new Intent(Intent.ActionView);
        intent.SetDataAndType(SharedFiles.AddressOf(application, this.ready), "application/vnd.android.package-archive");
        intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
        application.StartActivity(intent);
    }

    private async Task<(ReleaseManifest Release, string Package)?> FindReleaseAsync(CancellationToken cancellation) =>
        await this.finder.FindNewerAsync(AppVersion.Installed, cancellation) is { } release
            && release.Files.FirstOrDefault(file => file.Name.EndsWith(".apk", StringComparison.Ordinal)) is { } package
                ? (release, package.Name)
                : null;
}
