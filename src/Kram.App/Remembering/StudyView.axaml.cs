using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Kram.Core.Remembering;

namespace Kram.App.Remembering;

public sealed partial class StudyView : UserControl
{
    public StudyView()
    {
        this.InitializeComponent();
        this.AddHandler(KeyDownEvent, this.AnswerByKey, RoutingStrategies.Tunnel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Dispatcher.UIThread.Post(() => this.Focus());
    }

    // Space turns the card, 1 to 4 answer.
    private void AnswerByKey(object? sender, KeyEventArgs e)
    {
        if (this.DataContext is not StudyPage page)
        {
            return;
        }

        if (e.Key == Key.Space && page.CanTurn)
        {
            page.TurnCommand.Execute(null);
        }
        else if (e.Key == Key.Space && page.CanGoOn)
        {
            page.GoOnCommand.Execute(null);
        }
        else if (e.Key is >= Key.D1 and <= Key.D4 && page.CanAnswer)
        {
            page.AnswerCommand.Execute((Answer)(e.Key - Key.D1));
        }
        else
        {
            return;
        }

        this.Focus();
        e.Handled = true;
    }
}
