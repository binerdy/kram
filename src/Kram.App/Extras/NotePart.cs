using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Extras;

// What an extra shows below the text of a note.
public abstract class NotePart : ObservableObject
{
    // The note or what belongs to it may have changed. What the person is doing here stays.
    public abstract void Renew();

    // Keeps what the person has begun to write.
    public abstract void Save();
}
