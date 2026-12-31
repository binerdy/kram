namespace Kram.App.Foundation;

// Reminds of waiting flashcards, also while Kram is closed.
public interface IReminder
{
    Task TurnOnAsync(TimeOnly time);

    Task TurnOffAsync();
}
