using Avalonia.Controls;

namespace Kram.App.Frame;

public sealed class MainWindow : Window
{
    public MainWindow()
    {
        this.Title = "Kram";
        this.Width = 1280;
        this.Height = 840;
        this.MinWidth = 960;
        this.MinHeight = 600;
        this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }
}
