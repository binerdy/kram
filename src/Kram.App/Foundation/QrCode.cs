using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using QRCoder;

namespace Kram.App.Foundation;

public sealed partial class QrCode : Control
{
    static QrCode() => AffectsRender<QrCode>(TextProperty);

    [GeneratedStyledProperty]
    public partial string? Text { get; set; }

    // Always dark on white, as cameras struggle with inverted codes.
    public override void Render(DrawingContext context)
    {
        if (string.IsNullOrEmpty(this.Text))
        {
            return;
        }

        using var data = QRCodeGenerator.GenerateQrCode(this.Text, QRCodeGenerator.ECCLevel.M);
        var modules = data.ModuleMatrix;
        var size = Math.Min(this.Bounds.Width, this.Bounds.Height) / modules.Count;
        context.FillRectangle(Brushes.White, new Rect(0, 0, size * modules.Count, size * modules.Count), 12);
        for (var row = 0; row < modules.Count; row++)
        {
            for (var column = 0; column < modules.Count; column++)
            {
                if (modules[row][column])
                {
                    context.FillRectangle(Brushes.Black, new Rect(column * size, row * size, size + 0.3, size + 0.3));
                }
            }
        }
    }
}
