namespace Kram.Core.Syncing;

// Lets work with the notes happen only where nobody else touches them at the same time.
public interface IOwner
{
    Task<T> RunAsync<T>(Func<T> work);
}
