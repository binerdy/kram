using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Kram.Core.Foundation.Networking;

namespace Kram.Core.Syncing;

// Finds linked devices in the local network and keeps the notes the same on all of them.
public sealed class SyncHub : IAsyncDisposable
{
    public const int DefaultPort = 47475;

    private static readonly TimeSpan BeaconInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan NearbyTime = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan RegularInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan HandshakeTime = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Glance = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PauseAfterTrouble = TimeSpan.FromSeconds(1);

    private readonly string myName;
    private readonly DeviceList devices;
    private readonly SharedNotes notes;
    private readonly IOwner owner;
    private readonly TimeProvider time;
    private readonly TcpListener listener;
    private readonly UdpClient? beacons;
    private readonly CancellationTokenSource stopping = new();
    private readonly SemaphoreSlim oneAtATime = new(1);
    private readonly ConcurrentDictionary<string, Presence> presences = [];
    private readonly ConcurrentDictionary<Task, bool> conversations = [];
    private Task running = Task.CompletedTask;
    private volatile Invitation? invitation;
    private volatile string calling = string.Empty;
    private long changes;

    // Port 0 takes any free one and sends no beacons, so that tests stay among themselves.
    public SyncHub(string myId, string myName, DeviceList devices, SharedNotes notes, IOwner owner, TimeProvider time, int port = DefaultPort)
    {
        this.MyId = myId;
        this.myName = myName;
        this.devices = devices;
        this.notes = notes;
        this.owner = owner;
        this.time = time;
        this.listener = Listen(port);
        this.beacons = port == 0 ? null : OpenBeacons(port);
    }

    public event EventHandler? PresenceChanged;

    public string MyId { get; }

    public int Port => ((IPEndPoint)this.listener.LocalEndpoint).Port;

    public void Start() => this.running = Task.WhenAll(this.AcceptAsync(), this.LookAroundAsync(), this.HearBeaconsAsync());

    // Devices nearby get a change within a few seconds.
    public void NoteChange() => Interlocked.Increment(ref this.changes);

    public bool IsNearby(string id) => this.presences.TryGetValue(id, out var presence) && this.time.GetUtcNow() - Later(presence.HeardAt, presence.SyncedAt) < NearbyTime;

    public SyncProblem? ProblemWith(string id) => this.presences.GetValueOrDefault(id)?.Problem;

    public bool IsUpToDate(string id) => this.presences.TryGetValue(id, out var presence) && presence.Changes == Interlocked.Read(ref this.changes);

    public Invitation Invite(Func<string, Task<bool>> confirm) => this.invitation = new Invitation(this, confirm, this.time);

    // The other side of an invitation. Afterwards both have the same notes.
    public async Task<LinkedDevice> LinkAsync(string code, CancellationToken cancellation)
    {
        var link = LinkCode.Read(code) ?? throw new SyncException(SyncProblem.NotACode);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(this.stopping.Token, cancellation);
        var (channel, address) = await link.Way.CallAsync(Encoding.ASCII.GetBytes(link.Secret), stop.Token).ConfigureAwait(false);
        await using (channel)
        {
            await this.oneAtATime.WaitAsync(stop.Token).ConfigureAwait(false);
            try
            {
                var device = await this.IntroduceAsync(channel, address, _ => Task.FromResult(true), stop.Token).ConfigureAwait(false);
                await this.TalkAsync(channel, device, isCaller: true, stop.Token).ConfigureAwait(false);
                return device;
            }
            catch (Exception exception) when (Trouble.IsExpected(exception) && !cancellation.IsCancellationRequested)
            {
                throw new SyncException(SyncProblem.NotReachable, exception);
            }
            finally
            {
                this.oneAtATime.Release();
            }
        }
    }

    public SyncDoor OpenDoor() => new(this);

    // The other side of an open door.
    public SyncVisit Visit(string code)
    {
        var read = SyncCode.Read(code) ?? throw new SyncException(SyncProblem.NotACode);
        var device = this.devices.All.FirstOrDefault(device => device.Id.Equals(read.Device, StringComparison.OrdinalIgnoreCase)) ?? throw new SyncException(SyncProblem.NotLinked);
        return new SyncVisit(this, device.Id, read.Way);
    }

    public async ValueTask DisposeAsync()
    {
        await this.stopping.CancelAsync().ConfigureAwait(false);
        this.invitation?.Dispose();
        this.listener.Dispose();
        this.beacons?.Dispose();
        await this.running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Task.WhenAll(this.conversations.Keys).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        this.stopping.Dispose();
        this.oneAtATime.Dispose();
    }

    internal Way WayHere(string tunnel) => new(LocalNetwork.Addresses, this.Port, tunnel);

    internal void Close(Invitation old) => Interlocked.CompareExchange(ref this.invitation, null, old);

    // True if the other device was reached without a tunnel.
    internal async Task<bool> SyncAsync(string id, Way way, CancellationToken cancellation)
    {
        var device = this.devices.Find(id) ?? throw new SyncException(SyncProblem.NotLinked);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(this.stopping.Token, cancellation);
        var (channel, address) = await way.CallAsync(device.Key.ToArray(), stop.Token).ConfigureAwait(false);
        await using (channel)
        {
            this.calling = id;
            await this.oneAtATime.WaitAsync(stop.Token).ConfigureAwait(false);
            try
            {
                var reached = address.Length > 0 ? device with { Address = address, Port = way.Port } : device;
                await this.TalkAsync(channel, reached, isCaller: true, stop.Token).ConfigureAwait(false);
                return address.Length > 0;
            }
            finally
            {
                this.calling = string.Empty;
                this.oneAtATime.Release();
            }
        }
    }

    // Takes care of everyone who calls. No address stands for a call through a tunnel.
    internal Task ReceiveAsync(Stream stream, string address = "")
    {
        var conversation = this.AnswerAsync(stream, address);

        // Nothing may write into the notes after Kram closed them, so it has to be known what is still running.
        this.Hold(conversation);
        return conversation;
    }

    internal Task WhenQuietAsync() => Task.WhenAll(this.conversations.Keys);

    private static TcpListener Listen(int port)
    {
        var preferred = new TcpListener(IPAddress.Any, port);
        try
        {
            preferred.Start();
            return preferred;
        }
        catch (SocketException)
        {
            preferred.Dispose();
            var other = new TcpListener(IPAddress.Any, 0);
            other.Start();
            return other;
        }
    }

    // Without beacons, devices still find each other at their last address.
    private static UdpClient? OpenBeacons(int port)
    {
        var beacons = new UdpClient { EnableBroadcast = true };
        beacons.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        try
        {
            beacons.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            return beacons;
        }
        catch (SocketException)
        {
            beacons.Dispose();
            return null;
        }
    }

    private static DateTimeOffset Later(DateTimeOffset one, DateTimeOffset other) => one > other ? one : other;

    private async Task AcceptAsync()
    {
        while (!this.stopping.IsCancellationRequested)
        {
            try
            {
                var socket = await this.listener.AcceptSocketAsync(this.stopping.Token).ConfigureAwait(false);
                _ = this.ReceiveAsync(new NetworkStream(socket, ownsSocket: true), Way.AddressOf(socket));
            }
            catch (SocketException)
            {
                await Task.Delay(PauseAfterTrouble, this.time, this.stopping.Token).ConfigureAwait(false);
            }
        }
    }

    private void Hold(Task conversation)
    {
        this.conversations.TryAdd(conversation, true);
        _ = conversation.ContinueWith(done => this.conversations.TryRemove(done, out _), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    private async Task AnswerAsync(Stream stream, string address)
    {
        try
        {
            await using (stream)
            {
                var (device, channel) = await this.RecogniseAsync(stream).ConfigureAwait(false);
                await using (channel)
                {
                    await this.AnswerAsync(channel, device, address).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (Trouble.IsExpected(exception) || exception is SyncException)
        {
            // A stranger, or the other device went away. The next beacon brings another chance.
        }
    }

    private async Task AnswerAsync(SecureChannel channel, LinkedDevice? device, string address)
    {
        if (!await this.TakeTurnAsync(device).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            if (device is not null)
            {
                await this.TalkAsync(channel, address.Length > 0 ? device with { Address = address } : device, isCaller: false, this.stopping.Token).ConfigureAwait(false);
            }
            else if (Interlocked.Exchange(ref this.invitation, null) is { } accepted)
            {
                await this.WelcomeAsync(channel, address, accepted).ConfigureAwait(false);
            }
        }
        finally
        {
            this.oneAtATime.Release();
        }
    }

    // False if this call has to give way: devices that call each other at the same moment would wait for each other.
    private async Task<bool> TakeTurnAsync(LinkedDevice? device)
    {
        var start = Environment.TickCount64;
        while (!await this.oneAtATime.WaitAsync(Glance, this.stopping.Token).ConfigureAwait(false))
        {
            var isCalledBack = this.calling == device?.Id && string.CompareOrdinal(this.MyId, device.Id) < 0;
            if (device is not null && (isCalledBack || Environment.TickCount64 - start > LongestWait.TotalMilliseconds))
            {
                return false;
            }
        }

        return true;
    }

    private async Task WelcomeAsync(SecureChannel channel, string address, Invitation accepted)
    {
        accepted.Accept();
        try
        {
            var linked = await this.IntroduceAsync(channel, address, accepted.Confirm, this.stopping.Token).ConfigureAwait(false);
            await this.TalkAsync(channel, linked, isCaller: false, this.stopping.Token).ConfigureAwait(false);
            accepted.Complete(linked);
        }
        catch (Exception exception)
        {
            accepted.Fail(exception);
            throw;
        }
    }

    // No device stands for the invitation.
    private async Task<(LinkedDevice? Device, SecureChannel Channel)> RecogniseAsync(Stream stream)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(this.stopping.Token);
        timeout.CancelAfter(HandshakeTime);
        List<(LinkedDevice?, byte[])> known = [.. this.devices.All.Select(device => ((LinkedDevice?)device, device.Key.ToArray()))];
        if (this.invitation is { } open)
        {
            known.Add((null, open.Secret.ToArray()));
        }

        return await Handshake.AnswerAsync(stream, known, timeout.Token).ConfigureAwait(false);
    }

    private async Task<LinkedDevice> IntroduceAsync(SecureChannel channel, string address, Func<string, Task<bool>> confirm, CancellationToken cancellation)
    {
        await channel.SendAsync(new Introduction(this.MyId, this.myName, this.Port), cancellation).ConfigureAwait(false);
        var other = await channel.ReceiveAsync<Introduction>(cancellation).ConfigureAwait(false);
        var isWelcome = other.Id != this.MyId && await confirm(other.Name).WaitAsync(Invitation.Lifetime, this.time, cancellation).ConfigureAwait(false);
        await channel.SendAsync(isWelcome, cancellation).ConfigureAwait(false);
        if (!await channel.ReceiveAsync<bool>(Invitation.Lifetime, cancellation).ConfigureAwait(false) || !isWelcome)
        {
            throw new SyncException(SyncProblem.Refused);
        }

        var device = new LinkedDevice(other.Id, other.Name, channel.Derive("link"), address, other.Port) { Round = this.devices.Find(other.Id)?.Round ?? 0 };
        this.devices.Keep(device);
        return device;
    }

    private async Task TalkAsync(SecureChannel channel, LinkedDevice device, bool isCaller, CancellationToken cancellation)
    {
        var seen = Interlocked.Read(ref this.changes);
        var conversation = new SyncConversation(channel, device, this.MyId, this.myName, this.devices, this.notes, this.owner);
        try
        {
            var hasNews = await (isCaller ? conversation.CallAsync(cancellation) : conversation.AnswerAsync(cancellation)).ConfigureAwait(false);
            var now = this.time.GetUtcNow();
            this.Update(device.Id, known => known with { SyncedAt = now, Changes = seen, Problem = null });
            this.devices.Keep(this.devices.Find(device.Id)! with { Address = device.Address, Port = device.Port, LastSync = now });
            if (hasNews)
            {
                // Passes the news on to devices that the other one does not know.
                this.NoteChange();
            }
        }
        catch (SyncException exception)
        {
            this.Update(device.Id, known => known with { Problem = exception.Problem });
            throw;
        }
        finally
        {
            this.PresenceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task LookAroundAsync()
    {
        while (!this.stopping.IsCancellationRequested)
        {
            if (this.devices.All is { Count: > 0 } known)
            {
                await this.SendBeaconAsync(known).ConfigureAwait(false);

                // Some networks swallow beacons. The last address often still works.
                foreach (var device in known.Where(device => !this.IsNearby(device.Id) && device.Address.Length > 0))
                {
                    this.CallIfDue(device, device.Address, device.Port);
                }

                this.PresenceChanged?.Invoke(this, EventArgs.Empty);
            }

            await Task.Delay(BeaconInterval, this.time, this.stopping.Token).ConfigureAwait(false);
        }
    }

    private async Task SendBeaconAsync(IReadOnlyList<LinkedDevice> known)
    {
        if (this.beacons is null)
        {
            return;
        }

        var beacon = Beacon.Create(this.MyId, this.Port, known);
        foreach (var address in LocalNetwork.Broadcasts)
        {
            try
            {
                await this.beacons.SendAsync(beacon, new IPEndPoint(address, DefaultPort), this.stopping.Token).ConfigureAwait(false);
            }
            catch (SocketException)
            {
                // Some virtual networks refuse broadcasts. The real one still gets its beacon.
            }
        }
    }

    private async Task HearBeaconsAsync()
    {
        while (this.beacons is not null && !this.stopping.IsCancellationRequested)
        {
            try
            {
                var heard = await this.beacons.ReceiveAsync(this.stopping.Token).ConfigureAwait(false);
                if (Beacon.Recognise(heard.Buffer, this.devices.All) is var (device, port))
                {
                    this.Update(device.Id, known => known with { HeardAt = this.time.GetUtcNow() });
                    this.CallIfDue(device, heard.RemoteEndPoint.Address.ToString(), port);
                }
            }
            catch (SocketException)
            {
                // Windows reports here that nobody received an earlier beacon.
            }
        }
    }

    private void CallIfDue(LinkedDevice device, string address, int port)
    {
        var now = this.time.GetUtcNow();
        var presence = this.presences.GetValueOrDefault(device.Id);
        var hasReason = presence is null || presence.Changes != Interlocked.Read(ref this.changes) || now - presence.SyncedAt > RegularInterval;
        var wasJustTried = presence is not null && presence.TriedAt > presence.SyncedAt && now - presence.TriedAt < (this.IsNearby(device.Id) ? BeaconInterval : RetryInterval);
        if (hasReason && !wasJustTried && this.calling.Length == 0)
        {
            this.Update(device.Id, known => known with { TriedAt = now });
            this.Hold(this.TrySyncAsync(device.Id, address, port));
        }
    }

    private async Task TrySyncAsync(string id, string address, int port)
    {
        try
        {
            await this.SyncAsync(id, new Way([address], port), this.stopping.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (Trouble.IsExpected(exception) || exception is SyncException)
        {
            // Tried again soon.
        }
    }

    private void Update(string id, Func<Presence, Presence> change) => this.presences.AddOrUpdate(
        id,
        _ => change(new Presence(DateTimeOffset.MinValue, DateTimeOffset.MinValue, DateTimeOffset.MinValue, Changes: -1, Problem: null)),
        (_, known) => change(known));

    private sealed record Introduction(string Id, string Name, int Port);
}
