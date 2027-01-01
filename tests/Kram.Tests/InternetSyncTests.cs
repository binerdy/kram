using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Tunnels;
using Kram.Core.Syncing;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class InternetSyncTests : IAsyncDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly TestDevice desk;
    private readonly TestDevice phone;

    public InternetSyncTests()
    {
        var clock = new TestClock();
        this.desk = new TestDevice("desk", clock);
        this.phone = new TestDevice("phone", clock);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync()
    {
        await this.desk.DisposeAsync();
        await this.phone.DisposeAsync();
    }

    [Fact]
    public async Task Linking_works_inside_a_web_connection()
    {
        var note = this.desk.Write("Menhir", "A standing stone.");
        using var invitation = this.desk.Hub.Invite(_ => Task.FromResult(true));
        using var tunnel = new WebWay(invitation.TunnelPort);

        await this.phone.Hub.LinkAsync(Redirect(invitation.Code, tunnel.Port), Stop);

        Assert.Equal("phone", (await invitation.Linked).Name);
        Assert.Equal("A standing stone.", this.phone.TextOf(note.Id));
        Assert.Empty(this.desk.Devices.Find("phone")!.Address);
    }

    [Fact]
    public async Task While_both_pages_are_open_every_change_goes_over_at_once()
    {
        await this.desk.LinkWithAsync(this.phone);
        using var door = this.desk.Hub.OpenDoor();
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        var reached = new TaskCompletionSource<bool>();
        var received = new TaskCompletionSource();
        this.desk.Shared.Received += (_, _) => received.TrySetResult();

        var visit = this.phone.Hub.Visit(TestDevice.Nearby(door.Code));
        var staying = visit.StayAsync(isReached => reached.TrySetResult(isReached), leaving.Token);
        Assert.True(await reached.Task.WaitAsync(Patience, Stop));
        var note = await this.phone.RunAsync(() => this.phone.Write("From the phone"));
        this.phone.Hub.NoteChange();
        await received.Task.WaitAsync(Patience, Stop);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => staying);

        await this.desk.Hub.WhenQuietAsync();
        Assert.NotNull(this.desk.Notebook.Find(note.Id));
    }

    [Theory]
    [InlineData("GET / HTTP/1.1\r\nHost: x\r\n\r\n", "HTTP/1.1 404")]
    [InlineData("GET /sync HTTP/1.1\r\nHost: x\r\n\r\n", "HTTP/1.1 404")]
    [InlineData("GET /sync HTTP/1.1\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n\r\n", "Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=")]
    public async Task Only_visitors_that_know_the_way_get_past_the_door(string request, string answer)
    {
        using var door = this.desk.Hub.OpenDoor();
        using var visitor = new TcpClient();
        await visitor.ConnectAsync(IPAddress.Loopback, door.TunnelPort, Stop);

        await visitor.GetStream().WriteAsync(Encoding.ASCII.GetBytes(request), Stop);
        var reply = new byte[1024];
        var length = await visitor.GetStream().ReadAsync(reply, Stop);

        Assert.Contains(answer, Encoding.ASCII.GetString(reply, 0, length), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_stranger_who_finds_the_address_gets_no_answer()
    {
        using var door = this.desk.Hub.OpenDoor();
        await using var stream = await WebSocketDoor.KnockAsync(new Uri($"ws://127.0.0.1:{door.TunnelPort}/sync", UriKind.Absolute), Stop);

        await stream.WriteAsync(RandomNumberGenerator.GetBytes(4096), Stop);

        Assert.Equal(0, await stream.ReadAsync(new byte[1], Stop).AsTask().WaitAsync(Patience, Stop));
    }

    [Fact]
    public void Codes_survive_printing_and_scanning()
    {
        var way = new Way(["192.168.1.2", "10.0.0.7"], 47475, "wild-boar.trycloudflare.com");
        var link = new LinkCode(way, LinkCode.CreateSecret());
        var sync = new SyncCode(way, "device-k3x9");

        Assert.Equal(link.Print(), LinkCode.Read($" {link.Print()}\n")!.Print());
        Assert.Equal(sync.Print(), SyncCode.Read(sync.Print())!.Print());
        Assert.Equal("WILD-BOAR.TRYCLOUDFLARE.COM", SyncCode.Read(sync.Print())!.Way.Tunnel);
        Assert.Equal(way.Addresses, LinkCode.Read(link.Print())!.Way.Addresses);
        Assert.Matches("^[0-9A-Z./+:-]+$", link.Print() + sync.Print());
    }

    [Theory]
    [InlineData("KRAMSYNC1/10.0.0.7/99999/DESK")]
    [InlineData("KRAM1/10.0.0.7/47475/DESK")]
    [InlineData("HINKELSTEINSYNC1/10.0.0.7/47474/DESK/")]
    [InlineData("https://example.com")]
    public void Other_codes_are_refused(string code)
    {
        Assert.Equal(SyncProblem.NotACode, Assert.Throws<SyncException>(() => this.phone.Hub.Visit(code)).Problem);
        Assert.Equal(SyncProblem.NotLinked, Assert.Throws<SyncException>(() => this.phone.Hub.Visit("KRAMSYNC1/10.0.0.7/47475/DESK")).Problem);
    }

    [Theory]
    [InlineData("evil.example")]
    [InlineData("api.trycloudflare.com")]
    public void Only_addresses_of_cloudflare_count_as_a_tunnel(string host) => Assert.Empty(Way.Read(host, "1")!.Tunnel);

    [Fact]
    public async Task Linking_and_syncing_work_through_a_real_tunnel()
    {
        var program = Environment.GetEnvironmentVariable("KRAM_CLOUDFLARED");
        Assert.SkipUnless(File.Exists(program), "Set KRAM_CLOUDFLARED to the cloudflared program to go through the internet.");
        var tool = new TunnelProgram(Path.GetDirectoryName(program)!, _ => true);
        Assert.NotNull(await tool.FindInstalledAsync(Stop));
        using var http = new HttpClient();
        var note = this.desk.Write("Menhir", "A standing stone.");
        using (var invitation = this.desk.Hub.Invite(_ => Task.FromResult(true)))
        {
            await invitation.OpenTunnelAsync(tool, http, Stop);
            await this.phone.Hub.LinkAsync(OnlyTunnel(invitation.Code), Stop);
            await invitation.Linked;
        }

        Assert.Equal("A standing stone.", this.phone.TextOf(note.Id));
        this.phone.Rewrite(note.Id, "A tall standing stone.");
        using var door = this.desk.Hub.OpenDoor();
        await door.OpenTunnelAsync(tool, http, Stop);

        Assert.False(await this.phone.Hub.SyncAsync("desk", SyncCode.Read(door.Code)!.Way with { Addresses = [] }, Stop));

        await this.desk.Hub.WhenQuietAsync();
        Assert.Equal("A tall standing stone.", this.desk.TextOf(note.Id));
    }

    private static string Redirect(string code, int port)
    {
        var link = LinkCode.Read(code)!;
        return (link with { Way = new Way(["127.0.0.1"], port) }).Print();
    }

    private static string OnlyTunnel(string code)
    {
        var link = LinkCode.Read(code)!;
        return (link with { Way = link.Way with { Addresses = [] } }).Print();
    }
}
