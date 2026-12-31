using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Kram.App.Foundation;

namespace Kram.App.Remembering;

// Appears in the corner of the screen while Kram is closed. It knows how many cards wait, but not what they are about.
public sealed partial class ReminderWindow : Window
{
    private const int Distance = 16;

    private readonly Action open;

    public ReminderWindow()
        : this(0, () => { })
    {
    }

    public ReminderWindow(int waiting, Action open)
    {
        this.InitializeComponent();
        this.open = open;
        this.Message.Text = Texts.Format("reminder.waiting", waiting);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (this.Screens.Primary is { } screen)
        {
            var size = PixelSize.FromSize(this.FrameSize ?? this.ClientSize, screen.Scaling);
            this.Position = new PixelPoint(screen.WorkingArea.Right - size.Width - Distance, screen.WorkingArea.Bottom - size.Height - Distance);
        }
    }

    private void OpenKram(object? sender, RoutedEventArgs e)
    {
        this.open();
        this.Close();
    }

    private void CloseLater(object? sender, RoutedEventArgs e) => this.Close();
}
