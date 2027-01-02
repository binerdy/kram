using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Extras;

// The question of a card that is answered by doing something, so it shows by itself whether the person knew it.
public abstract class CardTask : ObservableObject
{
    public event EventHandler? Done;

    public bool IsFound { get; private set; }

    public abstract void ShowSolution();

    protected void Finish(bool isFound)
    {
        this.IsFound = isFound;
        this.Done?.Invoke(this, EventArgs.Empty);
    }
}
