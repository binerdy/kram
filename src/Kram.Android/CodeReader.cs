using ZXing;
using ZXing.Common;

namespace Kram.Android;

// Finds a QR code in the brightness values of a camera picture.
internal sealed class CodeReader
{
    private readonly BarcodeReaderGeneric reader = new()
    {
        AutoRotate = true,
        Options = new DecodingOptions { TryHarder = true, PossibleFormats = [BarcodeFormat.QR_CODE] },
    };

    public string? Read(byte[] brightness, int bytesPerRow, int width, int height) =>
        this.reader.Decode(new PlanarYUVLuminanceSource(brightness, bytesPerRow, height, 0, 0, width, height, false))?.Text;
}
