using AndroidX.Credentials;

namespace Kram.Android;

// The answer does not matter, only that there was one.
internal sealed class WakeUp : Java.Lang.Object, ICredentialManagerCallback
{
    private readonly TaskCompletionSource done = new();

    public Task Done => this.done.Task;

    public void OnResult(Java.Lang.Object? result) => this.done.TrySetResult();

    public void OnError(Java.Lang.Object e) => this.done.TrySetResult();
}
