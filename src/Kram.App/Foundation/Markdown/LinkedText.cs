using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;

namespace Kram.App.Foundation.Markdown;

// Text with links in the middle of a line that can be clicked.
public sealed class LinkedText : TextBlock
{
    private readonly List<(int Start, int End, string Target)> links = [];

    public Action<string>? Follow { get; set; }

    protected override Type StyleKeyOverride => typeof(TextBlock);

    public void Show(IEnumerable<Piece> pieces)
    {
        var position = 0;
        foreach (var piece in pieces)
        {
            var run = new Run(piece.Text)
            {
                FontWeight = piece.IsBold ? FontWeight.SemiBold : this.FontWeight,
                FontStyle = piece.IsItalic ? FontStyle.Italic : FontStyle.Normal,
            };
            if (piece.IsCode)
            {
                run[!TextElement.FontFamilyProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Mono");
            }

            if (piece.Target.Length > 0)
            {
                run[!TextElement.ForegroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Accent");
                this.links.Add((position, position + piece.Text.Length, piece.Target));
            }

            this.Inlines!.Add(run);
            position += piece.Text.Length;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        this.Cursor = this.FindTarget(e.GetPosition(this)) is null ? Cursor.Default : new Cursor(StandardCursorType.Hand);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (this.FindTarget(e.GetPosition(this)) is { } target)
        {
            this.Follow?.Invoke(target);
        }
    }

    private string? FindTarget(Point point)
    {
        var hit = this.TextLayout.HitTestPoint(point);
        return hit.IsInside ? this.links.Find(link => hit.TextPosition >= link.Start && hit.TextPosition < link.End).Target : null;
    }
}
