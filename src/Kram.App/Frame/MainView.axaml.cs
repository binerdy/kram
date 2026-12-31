using Avalonia.Controls;

namespace Kram.App.Frame;

public sealed partial class MainView : UserControl
{
    private const double NarrowBelow = 1180;

    public MainView() => this.InitializeComponent();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        this.Classes.Set("narrow", e.NewSize.Width < NarrowBelow);
    }
}
