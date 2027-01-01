using Avalonia;
using Avalonia.Controls;

namespace Kram.App.Foundation;

// Gives a view the class "narrow" while it has less room than it asks for, so that styles can arrange it differently.
public static partial class Narrow
{
    static Narrow() => BelowProperty.Changed.AddClassHandler<Control>((view, _) => view.SizeChanged += (_, e) => view.Classes.Set("narrow", e.NewSize.Width < GetBelow(view)));

    [GeneratedAttachedProperty]
    public static partial double GetBelow(Control view);
}
