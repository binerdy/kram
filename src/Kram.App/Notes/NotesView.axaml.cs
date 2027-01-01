using Avalonia.Controls;

namespace Kram.App.Notes;

public sealed partial class NotesView : UserControl
{
    private const double NarrowBelow = 640;

    public NotesView() => this.InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        this.Arrange(this.Bounds.Width);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        this.Arrange(e.NewSize.Width);
    }

    private void Arrange(double width)
    {
        if (width > 0 && this.DataContext is NotesPage page)
        {
            page.IsNarrow = width < NarrowBelow;
            this.Classes.Set("narrow", page.IsNarrow);
        }
    }
}
