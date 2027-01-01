namespace Kram.Core.Opening;

// Carries a wish for a passkey to Hinkelstein and its answer back, both in the JSON of WebAuthn. Every system has its own way.
public interface IWayToHinkelstein
{
    Task<string> AskAsync(bool isNew, string options, CancellationToken cancellation);
}
