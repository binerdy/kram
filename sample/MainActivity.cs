using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Android.App;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Credentials;
using AndroidX.Credentials.Exceptions;

namespace KramTry;

[Activity(Label = "Kram Test", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity, ICredentialManagerCallback
{
    private const string Site = "kram.binerdy.github.io";
    private static readonly string Input = Base64Url.EncodeToString("Kram notes v1"u8);

    private TextView status = null!;
    private EditText note = null!;
    private bool isNew;

    private string Notes => Path.Combine(this.FilesDir!.AbsolutePath, "notes.bin");

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var list = new LinearLayout(this) { Orientation = Orientation.Vertical };
        list.SetPadding(48, 220, 48, 48);
        this.note = new EditText(this) { Text = "Menhirs roll better downhill" };
        this.status = new TextView(this) { Text = File.Exists(this.Notes) ? "Locked" : "No notes yet", TextSize = 20 };
        list.AddView(this.note);
        list.AddView(this.Button("Create", this.Create));
        list.AddView(this.Button("Unlock", this.Unlock));
        list.AddView(this.status);
        this.SetContentView(list);
    }

    private Button Button(string text, Action click)
    {
        var button = new Button(this) { Text = text };
        button.SetAllCaps(false);
        button.Click += (_, _) => click();
        return button;
    }

    private static JsonObject Extensions() => new() { ["prf"] = new JsonObject { ["eval"] = new JsonObject { ["first"] = Input } } };

    private void Create()
    {
        this.isNew = true;
        var wish = new JsonObject
        {
            ["challenge"] = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32)),
            ["rp"] = new JsonObject { ["id"] = Site, ["name"] = "Kram" },
            ["user"] = new JsonObject { ["id"] = Base64Url.EncodeToString("kram"u8), ["name"] = "Notes", ["displayName"] = "Notes" },
            ["pubKeyCredParams"] = new JsonArray(new JsonObject { ["type"] = "public-key", ["alg"] = -7 }),
            ["authenticatorSelection"] = new JsonObject { ["residentKey"] = "required", ["userVerification"] = "required" },
            ["extensions"] = Extensions(),
        };
        ICredentialManager.Create(this).CreateCredentialAsync(this, new CreatePublicKeyCredentialRequest(wish.ToJsonString()), null, this.MainExecutor!, this);
    }

    private void Unlock()
    {
        this.isNew = false;
        var wish = new JsonObject
        {
            ["challenge"] = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32)),
            ["rpId"] = Site,
            ["userVerification"] = "required",
            ["extensions"] = Extensions(),
        };
        var request = new GetCredentialRequest.Builder().AddCredentialOption(new GetPublicKeyCredentialOption(wish.ToJsonString())).Build();
        ICredentialManager.Create(this).GetCredentialAsync(this, request, null, this.MainExecutor!, this);
    }

    public void OnResult(Java.Lang.Object? result)
    {
        var answer = this.isNew ? ((CreatePublicKeyCredentialResponse)result!).RegistrationResponseJson : ((PublicKeyCredential)((GetCredentialResponse)result!).Credential).AuthenticationResponseJson;
        var first = (string?)JsonNode.Parse(answer)!["clientExtensionResults"]?["prf"]?["results"]?["first"];
        if (first is null)
        {
            this.status.Text = "Signed in, but got no key";
            return;
        }

        using var aes = new AesGcm(HKDF.DeriveKey(HashAlgorithmName.SHA256, Base64Url.DecodeFromChars(first), 32, info: "notes"u8.ToArray()), 16);
        if (this.isNew)
        {
            var text = Encoding.UTF8.GetBytes(this.note.Text!);
            var file = new byte[12 + 16 + text.Length];
            RandomNumberGenerator.Fill(file.AsSpan(0, 12));
            aes.Encrypt(file.AsSpan(0, 12), text, file.AsSpan(28), file.AsSpan(12, 16));
            File.WriteAllBytes(this.Notes, file);
            this.status.Text = "Encrypted and locked";
            this.note.Text = string.Empty;
        }
        else if (!File.Exists(this.Notes))
        {
            this.status.Text = "Got a key!";
        }
        else
        {
            var file = File.ReadAllBytes(this.Notes);
            var text = new byte[file.Length - 28];
            aes.Decrypt(file.AsSpan(0, 12), file.AsSpan(28), file.AsSpan(12, 16), text);
            this.status.Text = $"Open: {Encoding.UTF8.GetString(text)}";
        }
    }

    public void OnError(Java.Lang.Object e) => this.status.Text = $"Problem: {e}";
}
