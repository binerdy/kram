using System.Net;
using System.Security.Cryptography;
using System.Text;
using Kram.App.Updating;
using Kram.Core.Updates;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class UpdateTests : IDisposable
{
    private readonly SoftwareSshKey sshKey = new();
    private readonly byte[] secret = RandomNumberGenerator.GetBytes(32);
    private readonly string folder = Directory.CreateTempSubdirectory("kram-updates").FullName;
    private readonly Dictionary<string, byte[]> website = [];

    [Fact]
    public async Task A_signed_newer_release_is_offered_and_downloaded()
    {
        await this.Publish("2026-12-27.18");
        var finder = this.Finder();

        var release = await finder.FindNewerAsync("2026-12-27.17", default);
        await finder.DownloadAsync(release!, "app.zip", this.folder, default);

        Assert.Equal("the app", await File.ReadAllTextAsync(Path.Combine(this.folder, "app.zip"), TestContext.Current.CancellationToken));
        Assert.Null(await finder.FindNewerAsync("2026-12-27.18", default));
        Assert.Null(await finder.FindNewerAsync("2027-01-01.1", default));
    }

    [Fact]
    public async Task A_changed_description_a_missing_touch_or_one_wrong_signature_is_refused()
    {
        await this.Publish("2026-12-27.18");
        var genuine = this.website["release.json"];

        this.website["release.json"] = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(genuine).Replace("2026-12-27.18", "2030-12-27.18", StringComparison.Ordinal));
        await this.IsRefused();

        this.website["release.json"] = genuine;
        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(this.sshKey.Sign(genuine, ReleaseSigner.Purpose, flags: 0));
        await this.IsRefused();
        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(this.sshKey.Sign(genuine, "file"));
        await this.IsRefused();
        using var stranger = new SoftwareSshKey();
        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(stranger.Sign(genuine, ReleaseSigner.Purpose));
        await this.IsRefused();

        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(this.sshKey.Sign(genuine, ReleaseSigner.Purpose));
        this.website["release.json.pqsig"] = ReleaseSigner.Sign(genuine, RandomNumberGenerator.GetBytes(32));
        await this.IsRefused();
        this.website["release.json.sig"] = "nonsense"u8.ToArray();
        await this.IsRefused();
    }

    [Fact]
    public async Task A_swapped_download_is_deleted()
    {
        await this.Publish("2026-12-27.18");
        var finder = this.Finder();
        var release = await finder.FindNewerAsync("2026-12-27.17", default);
        this.website["app.zip"] = "malware"u8.ToArray();

        await Assert.ThrowsAsync<UpdateException>(() => finder.DownloadAsync(release!, "app.zip", this.folder, default));

        Assert.Empty(Directory.EnumerateFiles(this.folder, "app.zip"));
    }

    [Theory]
    [InlineData("Kram-2026.1229.3-full.nupkg")]
    [InlineData("Kram-2026.1229.3-linux-full.nupkg")]
    public void The_packages_for_a_system_are_taken_from_its_list(string package) =>
        Assert.Equal([package], PackageList.Read($$"""{"Assets":[{"PackageId":"Kram","Version":"2026.1229.3","Type":"Full","FileName":"{{package}}","Size":55519631}]}"""));

    [Fact]
    public async Task A_release_signed_for_another_app_is_refused()
    {
        await this.Publish("2026-12-27.18");
        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(this.sshKey.Sign(this.website["release.json"], "hinkelstein-release"));
        await this.IsRefused();
    }

    [Fact]
    public void Kram_knows_who_may_sign_its_releases() => Assert.Single(ReleaseSource.ReadSigners());

    [Fact]
    public async Task Without_known_signers_nothing_is_updated()
    {
        await this.Publish("2026-12-27.18");
        using var http = new HttpClient(new Website(this.website));
        Assert.Null(await new UpdateFinder(http, new Uri("https://releases.example/", UriKind.Absolute), ReleaseSigner.ReadAll("# none yet\n")).FindNewerAsync("2026-12-27.17", default));
    }

    [Theory]
    [InlineData(SoftwareSshKey.Ed25519Kind)]
    [InlineData(SoftwareSshKey.EcdsaKind)]
    public void The_real_ssh_keygen_accepts_the_same_signatures_as_we_do(string kind)
    {
        using var key = new SoftwareSshKey(kind);
        var signature = key.Sign("hello"u8.ToArray(), ReleaseSigner.Purpose);
        Assert.True(SshSignature.IsValid(signature, "hello"u8, key.PrintPublicKey()));
        Assert.False(SshSignature.IsValid(signature, "hallo"u8, key.PrintPublicKey()));
        Assert.False(SshSignature.IsValid(key.Sign("hello"u8.ToArray(), ReleaseSigner.Purpose, flags: 0), "hello"u8, key.PrintPublicKey()));

        var keygen = Path.Combine(Environment.SystemDirectory, "OpenSSH", "ssh-keygen.exe");
        Assert.SkipUnless(File.Exists(keygen), "OpenSSH for Windows is not installed.");
        File.WriteAllText(Path.Combine(this.folder, "message.sig"), signature);
        File.WriteAllText(Path.Combine(this.folder, "allowed"), $"dev {kind} {Convert.ToBase64String(key.PrintPublicKey())}\n");

        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(keygen, $"-Y verify -f allowed -I dev -n {ReleaseSigner.Purpose} -s message.sig")
        {
            WorkingDirectory = this.folder,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        })!;
        process.StandardInput.Write("hello");
        process.StandardInput.Close();

        Assert.True(process.WaitForExit(20_000));
        Assert.True(process.ExitCode == 0, process.StandardError.ReadToEnd() + process.StandardOutput.ReadToEnd());
    }

    public void Dispose()
    {
        this.sshKey.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    private async Task Publish(string version)
    {
        await File.WriteAllTextAsync(Path.Combine(this.folder, "app.zip"), "the app");
        var manifest = (await ReleaseManifest.DescribeAsync(version, this.folder, default)).Print();
        File.Delete(Path.Combine(this.folder, "app.zip"));
        this.website["app.zip"] = "the app"u8.ToArray();
        this.website["release.json"] = manifest;
        this.website["release.json.sig"] = Encoding.ASCII.GetBytes(this.sshKey.Sign(manifest, ReleaseSigner.Purpose));
        this.website["release.json.pqsig"] = ReleaseSigner.Sign(manifest, this.secret);
    }

    private UpdateFinder Finder()
    {
        var signers = ReleaseSigner.ReadAll($"{Convert.ToBase64String(this.sshKey.PrintPublicKey())} {Convert.ToBase64String(ReleaseSigner.PublicKeyOf(this.secret))}");
        return new UpdateFinder(new HttpClient(new Website(this.website)), new Uri("https://releases.example/", UriKind.Absolute), signers);
    }

    private Task<UpdateException> IsRefused() => Assert.ThrowsAsync<UpdateException>(() => this.Finder().FindNewerAsync("2026-12-27.17", default));

    private sealed class Website(Dictionary<string, byte[]> files) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(files.TryGetValue(request.RequestUri!.AbsolutePath.TrimStart('/'), out var content)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
