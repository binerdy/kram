using Avalonia.Controls;
using Avalonia.Threading;

namespace Kram.App.Chess;

public sealed partial class GameView : UserControl
{
    public GameView()
    {
        this.InitializeComponent();
        this.MoveList.Follow = target => (this.DataContext as GameViewer)?.Jump(target);
        this.Writing.PropertyChanged += (_, change) =>
        {
            if (change.Property == IsVisibleProperty && this.Writing.IsVisible)
            {
                Dispatcher.UIThread.Post(() => this.Draft.Focus());
            }
        };
    }
}
