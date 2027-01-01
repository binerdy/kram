using System.Diagnostics.CodeAnalysis;
using Avalonia.Threading;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Syncing;

namespace Kram.App.Devices;

// Keeps the notes the same on all linked devices while Kram is open.
public sealed class SyncDesk(OpenKram open, IPlatform platform, string deviceId, TimeProvider time) : IOwner, IDisposable
{
    private static readonly TimeSpan LongestClosing = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource closing = new();

    [SuppressMessage("Usage", "CA2213", Justification = "Disposed in another thread, as the last conversation may still need this one.")]
    private SyncHub? hub;

    public event EventHandler? Changed;

    // Windows asks for permission as soon as a program listens to the network, so Kram waits until there is somebody to listen to.
    public void StartIfLinked()
    {
        if (open.Devices.All.Count > 0)
        {
            this.Start();
        }
    }

    public SyncHub Start()
    {
        if (this.hub is null)
        {
            this.hub = new SyncHub(deviceId, platform.DeviceName, open.Devices, open.Shared, this, time, platform.SyncPort);
            this.hub.PresenceChanged += (_, _) => Dispatcher.UIThread.Post(this.Announce);
            open.Changed += (_, _) => this.hub.NoteChange();
            this.hub.Start();
        }

        return this.hub;
    }

    public bool IsNearby(string id) => this.hub?.IsNearby(id) == true;

    public bool IsUpToDate(string id) => this.hub?.IsUpToDate(id) == true;

    public SyncProblem? ProblemWith(string id) => this.hub?.ProblemWith(id);

    // The pages work with the notes too, so everything happens in their thread.
    public Task<T> RunAsync<T>(Func<T> work) => Dispatcher.UIThread.InvokeAsync(work, DispatcherPriority.Background, this.closing.Token).GetTask();

    // Waits for the last conversation, because afterwards the key is gone.
    public void Dispose()
    {
        this.closing.Cancel();
        if (this.hub is { } running)
        {
            Task.Run(() => running.DisposeAsync().AsTask(), CancellationToken.None).Wait(LongestClosing, CancellationToken.None);
        }

        this.closing.Dispose();
    }

    private void Announce()
    {
        if (!this.closing.IsCancellationRequested)
        {
            this.Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
