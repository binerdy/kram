using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Foundation.Tunnels;

namespace Kram.App.Devices;

// Gets Cloudflare's program onto this computer, but only when the person says so.
public sealed partial class TunnelDesk(Workspace workspace, HttpClient http) : ObservableObject
{
    private const string Publisher = "Cloudflare, Inc.";

    private readonly TunnelProgram program = new(Path.Combine(workspace.Platform.DataFolder, "tools"), file => workspace.Platform.IsFrom(Publisher, file));

    public static bool IsPossibleHere => TunnelRelease.BuiltIn is not null;

    public HttpClient Http => http;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status), nameof(NextStep))]
    public partial string? Installed { get; private set; }

    public string Status => this.Installed is null ? Texts.Get("tunnel.missing") : Texts.Format("tunnel.installed", this.Installed);

    public string NextStep => this.Installed is null ? Texts.Format("tunnel.install", TunnelRelease.BuiltIn?.Megabytes) : Texts.Get("update.check");

    public static async Task<bool> TryAsync(Func<Task> work)
    {
        try
        {
            await work();
            return true;
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException or TimeoutException or OperationCanceledException or UnauthorizedAccessException
            or CryptographicException or JsonException or Win32Exception or ObjectDisposedException)
        {
            return false;
        }
    }

    // Null if the program is not here yet.
    public async Task<TunnelProgram?> FindAsync(CancellationToken cancellation)
    {
        TunnelRelease? found = null;
        await TryAsync(async () => found = IsPossibleHere ? await this.program.FindInstalledAsync(cancellation) : null);
        this.Installed = found?.Version;
        return found is null ? null : this.program;
    }

    // Null if this computer has to do without a tunnel.
    public async Task<TunnelProgram?> PrepareAsync(CancellationToken cancellation)
    {
        if (await this.FindAsync(cancellation) is { } found)
        {
            return found;
        }

        if (TunnelRelease.BuiltIn is not { } builtIn)
        {
            return null;
        }

        var question = new Question
        {
            Title = Texts.Get("tunnel.fetch"),
            Message = $"{Texts.Get("tunnel.fetchHelp")} {Texts.Get("tunnel.help")}",
            Accept = Texts.Format("tunnel.fetchYes", builtIn.Megabytes),
            Refuse = Texts.Get("tunnel.fetchNo"),
        };
        if (await workspace.Dialogs.AskAsync(question, cancellation))
        {
            await this.InstallAsync();
        }

        return this.Installed is null ? null : this.program;
    }

    [RelayCommand]
    public Task InstallAsync() => workspace.Activity.RunAsync("tunnel.busy", async cancellation =>
    {
        await this.FindAsync(cancellation);
        var newest = await this.FindNewestAsync(cancellation);
        if (this.Installed is { } installed && !newest.IsNewerThan(installed))
        {
            workspace.Activity.Tell(Texts.Get("tunnel.none"));
            return;
        }

        await this.program.InstallAsync(newest, http, cancellation);
        this.Installed = newest.Version;
        workspace.Activity.Tell(Texts.Format("tunnel.installed", newest.Version));
    });

    // Without GitHub's list, a first installation can still use the version Kram knows.
    private async Task<TunnelRelease> FindNewestAsync(CancellationToken cancellation)
    {
        var builtIn = TunnelRelease.BuiltIn!;
        try
        {
            var newest = await TunnelReleases.FindNewestAsync(http, cancellation);
            return newest?.IsNewerThan(builtIn.Version) == true ? newest : builtIn;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException && this.Installed is null)
        {
            return builtIn;
        }
    }
}
