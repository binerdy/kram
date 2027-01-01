using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Kram.App.Foundation;

public sealed partial class QuestionView : UserControl
{
    public QuestionView() => this.InitializeComponent();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (this.DataContext is Question { HasInput: true })
        {
            Dispatcher.UIThread.Post(() => this.InputBox.Focus());
        }
    }
}
