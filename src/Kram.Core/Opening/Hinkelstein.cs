using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Kram.Core.Opening;

// Asks Hinkelstein for a passkey with the WebAuthn extension PRF. Its answer holds a secret that only the YubiKey sets free.
// Site, user and input decide what the secret is: change one of them and existing notes no longer open.
public sealed class Hinkelstein(string pipeName = HinkelsteinPipe.DefaultName)
{
    private const string Site = "kram.binerdy.github.io";
    private const string Purpose = "Kram";
    private const int ChallengeSize = 32;
    private const int Es256 = -7;

    private static readonly string User = Base64Url.EncodeToString("kram"u8);
    private static readonly string Input = Base64Url.EncodeToString("Kram notes v1"u8);

    public Task<PasskeySecret> CreatePasskeyAsync(CancellationToken cancellation) => this.AskAsync(
        isNew: true,
        new JsonObject
        {
            ["challenge"] = CreateChallenge(),
            ["rp"] = new JsonObject { ["id"] = Site, ["name"] = "Kram" },
            ["user"] = new JsonObject { ["id"] = User, ["name"] = "Kram", ["displayName"] = "Kram" },
            ["pubKeyCredParams"] = new JsonArray(new JsonObject { ["type"] = "public-key", ["alg"] = Es256 }),
            ["authenticatorSelection"] = new JsonObject { ["residentKey"] = "required", ["userVerification"] = "required" },
            ["extensions"] = CreateExtensions(),
        },
        cancellation);

    public Task<PasskeySecret> AskForSecretAsync(string passkey, CancellationToken cancellation) => this.AskAsync(
        isNew: false,
        new JsonObject
        {
            ["challenge"] = CreateChallenge(),
            ["rpId"] = Site,
            ["allowCredentials"] = new JsonArray(new JsonObject { ["type"] = "public-key", ["id"] = passkey }),
            ["userVerification"] = "required",
            ["extensions"] = CreateExtensions(),
        },
        cancellation);

    private static string CreateChallenge() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(ChallengeSize));

    private static JsonObject CreateExtensions() => new() { ["prf"] = new JsonObject { ["eval"] = new JsonObject { ["first"] = Input } } };

    private async Task<PasskeySecret> AskAsync(bool isNew, JsonObject options, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["$type"] = "passkey",
            ["purpose"] = Purpose,
            ["page"] = $"https://{Site}",
            ["isNew"] = isNew,
            ["options"] = options.ToJsonString(),
        };
        var answer = JsonNode.Parse(await HinkelsteinPipe.AskAsync(request, pipeName, cancellation).ConfigureAwait(false));
        var secret = (string?)answer?["clientExtensionResults"]?["prf"]?["results"]?["first"]
            ?? throw new OpeningException(OpeningProblem.HinkelsteinIsTooOld);
        return new PasskeySecret((string)answer!["id"]!, Base64Url.DecodeFromChars(secret));
    }
}
