using System.Net;
using System.Net.Sockets;
using Kram.Core.Foundation.Networking;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Core.Syncing;
using Kram.Core.Syncing.Shelves;

namespace Kram.Tests.Support;

// A whole Kram without its pages, with a folder and a key of its own.
internal sealed class TestDevice : IAsyncDisposable, IOwner
{
    private readonly Lock notesLock = new();
    private readonly SealingKey key;

    public TestDevice(string name, TestClock clock, string? copyOf = null)
    {
        this.Name = name;
        this.Clock = clock;
        this.key = SealingKey.From(System.Text.Encoding.UTF8.GetBytes(name), "test");
        if (copyOf is not null)
        {
            Copy(copyOf, this.Path);
        }

        this.Notebook = new Notebook(this.Folder("notes"), clock);
        this.Cards = new CardBox(this.Folder("cards"), clock);
        this.Answers = new AnswerLog(this.Folder("answers"), name);
        this.Versions = new OtherVersions(this.Folder("versions"));
        this.Devices = new DeviceList(System.IO.Path.Combine(this.Path, "devices"), this.key.For("devices"));
        this.Shared = new SharedNotes([new NoteShelf(this.Notebook), new CardShelf(this.Cards), new AnswerShelf(this.Answers), new VersionShelf(this.Versions)]);
        this.Hub = new SyncHub(name, name, this.Devices, this.Shared, this, this.HubClock, port: 0);
        this.Hub.Start();
    }

    public string Name { get; }

    public TestClock Clock { get; }

    // Stands still, so that devices sync only when a test says so.
    public TestClock HubClock { get; } = new();

    public string Path { get; } = Directory.CreateTempSubdirectory("kram-device").FullName;

    public Notebook Notebook { get; }

    public CardBox Cards { get; }

    public AnswerLog Answers { get; }

    public OtherVersions Versions { get; }

    public DeviceList Devices { get; }

    public SharedNotes Shared { get; }

    public SyncHub Hub { get; }

    public string Mark => this.Shared.TakeStock().MarkOfAll();

    public static void Copy(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = System.IO.Path.Combine(to, System.IO.Path.GetRelativePath(from, file));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    // The addresses of this computer are replaced, so the test needs no network.
    public static string Nearby(string code)
    {
        var parts = code.Split('/');
        parts[1] = "127.0.0.1";
        return string.Join('/', parts);
    }

    public async Task LinkWithAsync(TestDevice other)
    {
        using var invitation = this.Hub.Invite(_ => Task.FromResult(true));
        await other.Hub.LinkAsync(Nearby(invitation.Code), TestContext.Current.CancellationToken);
        await invitation.Linked;
    }

    // A device that was linked before calls by itself when it starts, and then one of the two calls gives way.
    public async Task SyncWithAsync(TestDevice other)
    {
        var way = new Way(["127.0.0.1"], other.Hub.Port);
        try
        {
            await this.Hub.SyncAsync(other.Name, way, TestContext.Current.CancellationToken);
        }
        catch (IOException)
        {
            await other.Hub.WhenQuietAsync();
            await this.Hub.SyncAsync(other.Name, way, TestContext.Current.CancellationToken);
        }

        await other.Hub.WhenQuietAsync();
    }

    // The connection ends after some bytes have gone in either direction.
    public async Task SyncWithAsync(TestDevice other, int bytesUntilBroken)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var here = new TcpClient();
        var accepting = listener.AcceptTcpClientAsync();
        await here.ConnectAsync((IPEndPoint)listener.LocalEndpoint);
        using var there = await accepting;
        var life = new StrongBox(bytesUntilBroken);
        var calling = this.TalkAsync(new BreakingStream(here.GetStream(), life), other, isCaller: true);
        var answering = other.TalkAsync(new BreakingStream(there.GetStream(), life), this, isCaller: false);
        await Task.WhenAll(calling, answering);
    }

    public Task<T> RunAsync<T>(Func<T> work)
    {
        lock (this.notesLock)
        {
            return Task.FromResult(work());
        }
    }

    public Note Write(string name, string text = "") => this.Notebook.Save(new Note { Name = name, Text = text });

    public void Rewrite(string id, string text)
    {
        this.Clock.Pass(TimeSpan.FromMinutes(1));
        this.Notebook.Save(this.Notebook.Find(id)! with { Text = text });
    }

    public void Describe(string id, NoteKind kind, string description)
    {
        this.Clock.Pass(TimeSpan.FromMinutes(1));
        this.Notebook.Save(this.Notebook.Find(id)! with { Kind = kind, Description = description });
    }

    public string TextOf(string id) => this.Notebook.Find(id)!.Text;

    public async ValueTask DisposeAsync()
    {
        await this.Hub.DisposeAsync();
        this.key.Dispose();
        Directory.Delete(this.Path, recursive: true);
    }

    private SealedFolder Folder(string name) => new(System.IO.Path.Combine(this.Path, name), this.key.For(name), isShared: true);

    private async Task TalkAsync(Stream stream, TestDevice other, bool isCaller)
    {
        try
        {
            await using var mine = stream;
            var device = this.Devices.Find(other.Name)!;
            var channel = isCaller
                ? await Handshake.CallAsync(stream, device.Key.ToArray(), CancellationToken.None)
                : (await Handshake.AnswerAsync<string>(stream, [(other.Name, device.Key.ToArray())], CancellationToken.None)).Channel;
            await using var closing = channel;
            var conversation = new SyncConversation(channel, device, this.Name, this.Name, this.Devices, this.Shared, this);
            await (isCaller ? conversation.CallAsync(CancellationToken.None) : conversation.AnswerAsync(CancellationToken.None));
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException)
        {
            // This is what the test is about.
        }
    }
}
