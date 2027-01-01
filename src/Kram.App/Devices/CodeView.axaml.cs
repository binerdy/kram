using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace Kram.App.Devices;

public sealed partial class CodeView : UserControl
{
    public CodeView() => this.InitializeComponent();

    private async void Copy(object? sender, RoutedEventArgs e)
    {
        if (this.DataContext is CodePage page && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(page.Code);
            page.NoteCopied();
        }
    }
}
