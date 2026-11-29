using FaceRecognition.Core.Models;

namespace FaceRecognition.App.Presentation;

internal static class PreviewFrameBitmapConverter
{
    public static Bitmap CreateBitmap(PreviewFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        using var stream = new MemoryStream(frame.PngBytes.ToArray(), writable: false);
        using Image decoded = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
        return new Bitmap(decoded);
    }
}
