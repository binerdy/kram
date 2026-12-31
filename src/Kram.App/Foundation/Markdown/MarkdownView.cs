using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace Kram.App.Foundation.Markdown;

public sealed partial class MarkdownView : StackPanel
{
    private const double TextLineHeight = 25;
    private const double Indent = 22;

    private static readonly double[] HeadingSizes = [23, 20, 17];

    public MarkdownView() => this.Spacing = 12;

    public Action<string>? Follow { get; set; }

    [GeneratedStyledProperty]
    public partial IReadOnlyList<Block>? Blocks { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BlocksProperty)
        {
            this.Children.Clear();
            this.Children.AddRange((this.Blocks ?? []).Select(this.Build));
        }
    }

    private static Border Frame(Control content, string brush, Thickness border, Thickness padding) =>
        new() { Child = content, [!Border.BorderBrushProperty] = new DynamicResourceExtension(brush), BorderThickness = border, Padding = padding };

    private Control Build(Block block) => block.Kind switch
    {
        BlockKind.Heading => this.Write(block, HeadingSizes[Math.Min(block.Level, HeadingSizes.Length) - 1], FontWeight.SemiBold),
        BlockKind.Item => this.BuildItem(block),
        BlockKind.Quote => Frame(this.Write(block), "Accent", new Thickness(3, 0, 0, 0), new Thickness(14, 2)),
        BlockKind.Code => Frame(this.Write(block), "Line", new Thickness(1), new Thickness(14, 10)),
        BlockKind.Line => Frame(new Panel(), "Line", new Thickness(0, 1, 0, 0), default),
        _ => this.Write(block),
    };

    private DockPanel BuildItem(Block block)
    {
        var mark = new TextBlock { Text = block.Mark, MinWidth = Indent, LineHeight = TextLineHeight };
        DockPanel.SetDock(mark, Dock.Left);
        return new DockPanel { Margin = new Thickness(Indent * block.Level, -6, 0, 0), Children = { mark, this.Write(block) } };
    }

    private LinkedText Write(Block block, double size = 15, FontWeight weight = FontWeight.Normal)
    {
        var text = new LinkedText { FontSize = size, FontWeight = weight, LineHeight = Math.Max(TextLineHeight, size * 1.35) };
        text.Show(block.Pieces);
        text.Follow = target => this.Follow?.Invoke(target);
        return text;
    }
}
