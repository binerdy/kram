using System.Text;
using System.Text.Json.Nodes;
using Kram.Core.Opening;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class OpeningTests : IDisposable
{
    private readonly TestDisk disk = new();

    private string DoorPath => Path.Combine(this.disk.Path, "door.json");

    public void Dispose() => this.disk.Dispose();

    [Fact]
    public void The_recovery_code_and_the_passkey_open_the_same_notes()
    {
        var code = RecoveryCode.Create();
        var secret = new PasskeySecret("id", Encoding.UTF8.GetBytes("thirty-two bytes from Hinkelstein"));
        var door = new Door(this.DoorPath);
        using var key = door.Create(code);
        door.Add(secret, key);
        var box = key.Seal("menhir"u8, "note");

        var reopened = new Door(this.DoorPath);
        using var byCode = reopened.Open(RecoveryCode.Read(code.ToString())!);
        using var byPasskey = reopened.Open(secret);

        Assert.Equal("menhir"u8, byCode.Open(box, "note"));
        Assert.Equal("menhir"u8, byPasskey.Open(box, "note"));
        Assert.Equal("id", reopened.Passkey);
    }

    [Fact]
    public void Everything_else_stays_outside()
    {
        var door = new Door(this.DoorPath);
        using var key = door.Create(RecoveryCode.Create());

        Assert.Equal(OpeningProblem.WrongRecoveryCode, Assert.Throws<OpeningException>(() => door.Open(RecoveryCode.Create())).Problem);
        Assert.Equal(OpeningProblem.PasskeyNotFound, Assert.Throws<OpeningException>(() => door.Open(new PasskeySecret("id", new byte[32]))).Problem);
        Assert.Throws<InvalidOperationException>(() => door.Create(RecoveryCode.Create()));
    }

    [Fact]
    public void A_new_recovery_code_takes_the_place_of_the_former_one()
    {
        var (former, code) = (RecoveryCode.Create(), RecoveryCode.Create());
        var secret = new PasskeySecret("id", new byte[32]);
        var door = new Door(this.DoorPath);
        using var key = door.Create(former);
        door.Add(secret, key);
        var box = key.Seal("menhir"u8, "note");

        door.Replace(code, key);

        var reopened = new Door(this.DoorPath);
        using var byCode = reopened.Open(code);
        using var byPasskey = reopened.Open(secret);
        Assert.Equal("menhir"u8, byCode.Open(box, "note"));
        Assert.Equal("menhir"u8, byPasskey.Open(box, "note"));
        Assert.Equal(OpeningProblem.WrongRecoveryCode, Assert.Throws<OpeningException>(() => reopened.Open(former)).Problem);
    }

    [Fact]
    public void A_recovery_code_forgives_how_it_is_typed()
    {
        var code = string.Join('-', Enumerable.Repeat("0A1B", 13));

        Assert.Equal(code.Length, RecoveryCode.Create().ToString().Length);
        Assert.Equal(code, RecoveryCode.Read(string.Join(' ', Enumerable.Repeat("oaLb", 13)))!.ToString());
        Assert.Null(RecoveryCode.Read(code[..^1]));
    }

    [Fact]
    public async Task Hinkelstein_is_asked_for_a_passkey_and_hands_over_its_secret()
    {
        var pipe = $"kram-test-{Guid.NewGuid():N}";
        var asked = FakeHinkelstein.AnswerOnceAsync(pipe, """{"problem":"None","values":["{\"id\":\"cGFzcw\",\"clientExtensionResults\":{\"prf\":{\"results\":{\"first\":\"c2VjcmV0\"}}}}"],"detail":""}""");

        var secret = await new Hinkelstein(new HinkelsteinPipe(pipe)).AskForSecretAsync("cGFzcw", CancellationToken.None);

        Assert.Equal("cGFzcw", secret.Passkey);
        Assert.Equal("secret"u8, secret.Secret.Span);
        var request = await asked;
        Assert.Equal("passkey", (string?)request["$type"]);
        Assert.Equal("https://kram.binerdy.github.io", (string?)request["page"]);
        Assert.Equal("kram.binerdy.github.io", (string?)JsonNode.Parse((string)request["options"]!)!["rpId"]);
    }

    [Theory]
    [InlineData("""{"problem":"Refused","values":[],"detail":""}""", OpeningProblem.Refused)]
    [InlineData("""{"problem":"NotFound","values":[],"detail":"x"}""", OpeningProblem.PasskeyNotFound)]
    [InlineData("""{"problem":"Unreadable","values":[],"detail":""}""", OpeningProblem.Failed)]
    [InlineData("""{"problem":"None","values":["{\"id\":\"cGFzcw\",\"clientExtensionResults\":{}}"],"detail":""}""", OpeningProblem.HinkelsteinIsTooOld)]
    [InlineData("nonsense", OpeningProblem.Failed)]
    public async Task What_goes_wrong_in_hinkelstein_has_a_name(string reply, OpeningProblem problem)
    {
        var pipe = $"kram-test-{Guid.NewGuid():N}";
        _ = FakeHinkelstein.AnswerOnceAsync(pipe, reply);

        var exception = await Assert.ThrowsAsync<OpeningException>(() => new Hinkelstein(new HinkelsteinPipe(pipe)).CreatePasskeyAsync(CancellationToken.None));

        Assert.Equal(problem, exception.Problem);
    }

    [Fact]
    public async Task Without_hinkelstein_nobody_waits_long()
    {
        var exception = await Assert.ThrowsAsync<OpeningException>(() => new Hinkelstein(new HinkelsteinPipe($"kram-test-{Guid.NewGuid():N}")).CreatePasskeyAsync(CancellationToken.None));

        Assert.Equal(OpeningProblem.HinkelsteinIsNotRunning, exception.Problem);
    }
}
