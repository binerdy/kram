using System.Runtime.Versioning;
using System.Security.Cryptography;
using Kram.Core.Foundation.Tunnels;
using Kram.Desktop.Windows;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class TunnelProgramTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("kram-tunnel").FullName;
    private readonly FakeGitHub gitHub = new();
    private readonly HttpClient http;

    public TunnelProgramTests() => this.http = new HttpClient(this.gitHub);

    public void Dispose()
    {
        this.http.Dispose();
        this.gitHub.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Fact]
    public async Task The_newest_version_is_installed_and_found_until_somebody_changes_it()
    {
        SkipWithoutTunnels();
        var program = new TunnelProgram(this.folder, _ => true);
        var newest = (await TunnelReleases.FindNewestAsync(this.http, TestContext.Current.CancellationToken))!;

        await program.InstallAsync(newest, this.http, TestContext.Current.CancellationToken);

        Assert.Equal("2099.1.0", (await program.FindInstalledAsync(TestContext.Current.CancellationToken))!.Version);
        await File.AppendAllTextAsync(program.File, "!", TestContext.Current.CancellationToken);
        Assert.Null(await program.FindInstalledAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_wrong_or_unsigned_file_is_thrown_away_and_the_installed_one_stays(bool isUnsigned)
    {
        SkipWithoutTunnels();
        await new TunnelProgram(this.folder, _ => true).InstallAsync((await TunnelReleases.FindNewestAsync(this.http, TestContext.Current.CancellationToken))!, this.http, TestContext.Current.CancellationToken);
        this.gitHub.Version = "2099.2.0";
        this.gitHub.Digest = isUnsigned ? null : $"sha256:{new string('0', 64)}";
        var program = new TunnelProgram(this.folder, _ => !isUnsigned);
        var next = (await TunnelReleases.FindNewestAsync(this.http, TestContext.Current.CancellationToken))!;

        await Assert.ThrowsAsync<CryptographicException>(() => program.InstallAsync(next, this.http, TestContext.Current.CancellationToken));

        Assert.Equal("2099.1.0", (await program.FindInstalledAsync(TestContext.Current.CancellationToken))!.Version);
        Assert.Equal(2, Directory.GetFiles(this.folder).Length);
    }

    [Theory]
    [InlineData("2099.1.0", "")]
    [InlineData("2099.1.0", "sha512:00")]
    [InlineData("../../evil/1", null)]
    [InlineData("v2099.1.0", null)]
    public async Task A_release_without_a_clear_version_and_fingerprint_is_ignored(string version, string? digest)
    {
        (this.gitHub.Version, this.gitHub.Digest) = (version, digest);

        Assert.Null(await TunnelReleases.FindNewestAsync(this.http, TestContext.Current.CancellationToken));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Windows_says_who_signed_a_program_and_whether_it_was_changed()
    {
        var signed = Environment.ProcessPath!;
        Assert.SkipUnless(OperatingSystem.IsWindows() && Path.GetFileNameWithoutExtension(signed) == "dotnet", "Needs Windows and the signed dotnet.exe.");
        var changed = Path.Combine(this.folder, "changed.part");
        var content = File.ReadAllBytes(signed);
        content[content.Length / 2] ^= 1;
        File.WriteAllBytes(changed, content);
        var copied = Path.Combine(this.folder, "copied.part");
        File.Copy(signed, copied);

        Assert.True(ProgramSignature.IsFrom("Microsoft Corporation", copied));
        Assert.False(ProgramSignature.IsFrom("Cloudflare, Inc.", copied));
        Assert.False(ProgramSignature.IsFrom("Microsoft Corporation", changed));
        Assert.False(ProgramSignature.IsFrom("Microsoft Corporation", typeof(TunnelProgramTests).Assembly.Location));
    }

    private static void SkipWithoutTunnels() => Assert.SkipWhen(TunnelRelease.BuiltIn is null, "There is no tunnel for this computer.");
}
