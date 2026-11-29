using FaceRecognition.Core.Models;

namespace FaceRecognition.App.Presentation;

internal static class FaceOverlayRenderer
{
    private const float OutlineWidth = 3F;

    public static Bitmap CreateBitmap(FaceDetectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        Bitmap bitmap = PreviewFrameBitmapConverter.CreateBitmap(result.Frame);
        try
        {
            using Graphics graphics = Graphics.FromImage(bitmap);
            using var outline = new Pen(Color.LimeGreen, OutlineWidth);

            foreach (FaceRegion region in result.Regions)
            {
                graphics.DrawRectangle(
                    outline,
                    region.X,
                    region.Y,
                    Math.Max(1, region.Width - 1),
                    Math.Max(1, region.Height - 1));
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}
