using Android.Runtime;
using AndroidX.Credentials;
using AndroidX.Credentials.Exceptions.DomErrors;
using AndroidX.Credentials.Exceptions.PublicKeyCredential;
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

    public void OnError(Java.Lang.Object e) => this.json.TrySetException(Explain(e));

    private static OpeningException Explain(Java.Lang.Object problem) => problem.Class.SimpleName switch
    {
        "CreateCredentialCancellationException" or "GetCredentialCancellationException" => new OpeningException(OpeningProblem.Refused),
        nameof(CreatePublicKeyCredentialDomException) when problem.JavaCast<CreatePublicKeyCredentialDomException>() is { DomError: SecurityError } => new OpeningException(OpeningProblem.HinkelsteinIsNotChosen),
        "NoCredentialException" => new OpeningException(OpeningProblem.PasskeyNotFound),
        "CreateCredentialNoCreateOptionException" or "CreateCredentialProviderConfigurationException" or "GetCredentialProviderConfigurationException"
            or "CreateCredentialUnsupportedException" or "GetCredentialUnsupportedException" => new OpeningException(OpeningProblem.HinkelsteinIsNotChosen),
        _ => new OpeningException(OpeningProblem.Failed, problem.ToString()),
    };
}
