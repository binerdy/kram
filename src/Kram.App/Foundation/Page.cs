using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Foundation;

public abstract class Page : ObservableObject
{
    public abstract string Title { get; }

    // Called when the page comes into view.
    public virtual void Refresh()
    {
    }

    // Called when another page takes over or Kram closes.
    public virtual void Leave() => this.Save();

    // Also called when Kram goes into the background: a phone may end it there without asking.
    public virtual void Save()
    {
    }

    // False if there is nothing left to go back to on this page.
    public virtual bool GoBack() => false;
}
