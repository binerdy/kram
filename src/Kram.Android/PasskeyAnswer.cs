using AndroidX.Credentials;
using Kram.Core.Opening;

namespace Kram.Android;

internal sealed class PasskeyAnswer : Java.Lang.Object, ICredentialManagerCallback
{
    private readonly TaskCompletionSource<string> json = new();

    public Task<string> Json => this.json.Task;

    public void OnResult(Java.Lang.Object? result) => this.json.TrySetResult(result switch
    {
        CreatePublicKeyCredentialResponse created => created.RegistrationResponseJson,
        GetCredentialResponse { Credential: PublicKeyCredential found } => found.AuthenticationResponseJson,
        _ => string.Empty,
    });

    public void OnError(Java.Lang.Object e) => this.json.TrySetException(e.Class.SimpleName switch
    {
        "CreateCredentialCancellationException" or "GetCredentialCancellationException" => new OpeningException(OpeningProblem.Refused),
        "NoCredentialException" => new OpeningException(OpeningProblem.PasskeyNotFound),
        "CreateCredentialNoCreateOptionException" or "CreateCredentialProviderConfigurationException" or "GetCredentialProviderConfigurationException"
            or "CreateCredentialUnsupportedException" or "GetCredentialUnsupportedException" => new OpeningException(OpeningProblem.HinkelsteinIsNotChosen),
        _ => new OpeningException(OpeningProblem.Failed, e.ToString()),
    });
}
