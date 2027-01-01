using Android.OS;
using AndroidX.Credentials;
using Kram.Core.Opening;

namespace Kram.Android;

// Android passes the wish on to the app that the person chose for passkeys.
internal sealed class CredentialManagerWay(KramApplication application) : IWayToHinkelstein
{
    public async Task<string> AskAsync(bool isNew, string options, CancellationToken cancellation)
    {
        var screen = application.Screen ?? throw new OpeningException(OpeningProblem.Refused);
        using var stop = new CancellationSignal();
        await using var registration = cancellation.Register(stop.Cancel);
        var manager = ICredentialManager.Create(screen);
        var answer = new PasskeyAnswer();
        if (isNew)
        {
            manager.CreateCredentialAsync(screen, new CreatePublicKeyCredentialRequest(options), stop, screen.MainExecutor!, answer);
        }
        else
        {
            var wish = new GetCredentialRequest.Builder().AddCredentialOption(new GetPublicKeyCredentialOption(options)).Build();
            manager.GetCredentialAsync(screen, wish, stop, screen.MainExecutor!, answer);
        }

        return await answer.Json.WaitAsync(cancellation);
    }
}
