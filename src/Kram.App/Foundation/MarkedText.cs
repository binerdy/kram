using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Kram.Core.Foundation.Merging;

namespace Kram.App.Foundation;

// A text with everything tinted that is different in the other version.
public sealed partial class MarkedText : SelectableTextBlock
{
    [GeneratedStyledProperty]
    public partial IReadOnlyList<TextPart>? Parts { get; set; }

    protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PartsProperty)
        {
            this.Inlines = [.. (this.Parts ?? []).Select(Write)];
        }
    }

    private static Run Write(TextPart part)
    {
        var run = new Run(part.Text);
        if (part.IsDifferent)
        {
            run[!TextElement.BackgroundProperty] = new DynamicResourceExtension("AccentSoft");
        }

        return run;
    }
}
