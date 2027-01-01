using Android.Content;
using Android.OS;
using Android.Provider;
using AndroidX.Credentials;
using Kram.Core.Opening;

namespace Kram.Android;

// Android passes the wish on. Left to itself it prefers Google, which refuses apps without a website.
internal sealed class CredentialManagerWay(KramApplication application) : IWayToHinkelstein
{
    private const string Hinkelstein = "io.github.binerdy.hinkelstein";

    public static void Choose(Context screen)
    {
        // Since Android 15, one page of the settings decides about passkeys and can already point to an app.
        using var page = OperatingSystem.IsAndroidVersionAtLeast(35)
            ? new Intent(Settings.ActionCredentialProvider, global::Android.Net.Uri.Parse($"package:{Hinkelstein}"))
            : new Intent(Settings.ActionSettings);
        screen.StartActivity(page);
    }

    public async Task<string> AskAsync(bool isNew, string options, CancellationToken cancellation)
    {
        var screen = application.Screen ?? throw new OpeningException(OpeningProblem.Refused);
        using var stop = new CancellationSignal();
        await using var registration = cancellation.Register(stop.Cancel);
        using var service = new ComponentName(Hinkelstein, $"{Hinkelstein}.PasskeyService");
        var manager = ICredentialManager.Create(screen);
        await WakeAsync(manager, screen, service, stop);
        var answer = new PasskeyAnswer();
        if (isNew)
        {
            manager.CreateCredentialAsync(screen, new CreatePublicKeyCredentialRequest(options, null, false, null, service.FlattenToString(), false), stop, screen.MainExecutor!, answer);
        }
        else
        {
            var wish = new GetCredentialRequest.Builder().AddCredentialOption(new GetPublicKeyCredentialOption(options, null, [service])).Build();
            manager.GetCredentialAsync(screen, wish, stop, screen.MainExecutor!, answer);
        }

        return await answer.Json.WaitAsync(cancellation);
    }

    // Android waits only three seconds for Hinkelstein, which may take longer to start. This question shows nothing on the screen.
    private static Task WakeAsync(ICredentialManager manager, MainActivity screen, ComponentName service, CancellationSignal stop)
    {
        var awake = new WakeUp();
        var question = new GetPublicKeyCredentialOption($$"""{"challenge":"AA","rpId":"{{Core.Opening.Hinkelstein.Site}}"}""", null, [service]);
        manager.PrepareGetCredentialAsync(new GetCredentialRequest.Builder().AddCredentialOption(question).Build(), stop, screen.MainExecutor!, awake);
        return awake.Done;
    }
}
