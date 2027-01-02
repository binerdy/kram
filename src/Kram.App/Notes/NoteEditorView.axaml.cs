using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Kram.Core.Notes;
using Kram.Core.Tidying;

namespace Kram.App.Notes;

public sealed partial class NoteEditorView : UserControl
{
    private bool isTyping;

    public NoteEditorView()
    {
        this.InitializeComponent();
        this.TextArea.PropertyChanged += this.FollowCaret;
        this.TextArea.AddHandler(KeyDownEvent, this.SteerPicker, RoutingStrategies.Tunnel);
        this.PickerList.AddHandler(PointerReleasedEvent, (_, _) => this.InsertLink(), RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private NoteEditor? Editor => this.DataContext as NoteEditor;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Dispatcher.UIThread.Post(() =>
        {
            var start = this.Editor?.Name.Length > 0 ? this.TextArea : this.NameBox;
            start.Focus();
            start.CaretIndex = start.Text?.Length ?? 0;
        });
    }

    private void FollowCaret(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty)
        {
            this.isTyping = this.TextArea.IsFocused;
        }
        else if (e.Property == TextBox.CaretIndexProperty && this.Editor is { } editor)
        {
            // Walking through a text with the arrow keys must not open the picker, as it would take the keys.
            if (this.isTyping || editor.Picker.IsOpen)
            {
                editor.Picker.Follow(this.TextArea.Text ?? string.Empty, this.TextArea.CaretIndex, editor.Id);
            }

            this.isTyping = false;
        }
    }

    private void SteerPicker(object? sender, KeyEventArgs e)
    {
        if (this.Editor is not { Picker.IsOpen: true } editor)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                editor.Picker.Move(1);
                break;
            case Key.Up:
                editor.Picker.Move(-1);
                break;
            case Key.Enter or Key.Tab when editor.Picker.Chosen is not null:
                this.InsertLink();
                break;
            case Key.Escape:
                editor.Picker.Dismiss();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void InsertLink()
    {
        if (this.Editor is { Picker.Chosen: not null } editor)
        {
            this.Write(editor.Picker.Insert(this.TextArea.Text ?? string.Empty));
        }
    }

    private void LinkHere(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: CloseNote close })
        {
            var text = this.TextArea.Text ?? string.Empty;
            var caret = Math.Clamp(this.TextArea.CaretIndex, 0, text.Length);
            var link = LinkMarkdown.Print(close.Note.Name, close.Note.Id);
            this.Write((text.Insert(caret, link), caret + link.Length));
        }
    }

    private void Write((string Text, int Caret) changed)
    {
        this.TextArea.Text = changed.Text;
        this.TextArea.CaretIndex = changed.Caret;
        this.TextArea.Focus();
    }
}
