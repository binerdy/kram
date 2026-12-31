using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Foundation;

public abstract class Page : ObservableObject
{
    public abstract string Title { get; }

    // Called when the page comes into view.
    public virtual void Refresh()
    {
    }

    // Called when another page takes over or Kram closes. Unsaved work is saved here.
    public virtual void Leave()
    {
    }
}
