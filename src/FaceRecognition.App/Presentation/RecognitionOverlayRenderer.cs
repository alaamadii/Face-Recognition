using System.Globalization;
using FaceRecognition.Core.Models;

namespace FaceRecognition.App.Presentation;

internal static class RecognitionOverlayRenderer
{
    public static Bitmap CreateBitmap(RecognitionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Bitmap bitmap = PreviewFrameBitmapConverter.CreateBitmap(result.Frame);

        try
        {
            using Graphics graphics = Graphics.FromImage(bitmap);
            using var font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            foreach (RecognitionPrediction prediction in result.Predictions)
            {
                Color color = prediction.IsKnown ? Color.LimeGreen : Color.Orange;
                using var outline = new Pen(color, 3F);
                FaceRegion region = prediction.Region;
                graphics.DrawRectangle(
                    outline,
                    region.X,
                    region.Y,
                    Math.Max(1, region.Width - 1),
                    Math.Max(1, region.Height - 1));

                string label = prediction.IsKnown
                    ? prediction.DisplayLabel!.Value
                    : "Bilinmiyor";
                string text = $"{label} · LBPH d={prediction.Distance.Value.ToString("F2", CultureInfo.InvariantCulture)}";
                SizeF textSize = graphics.MeasureString(text, font);
                float textY = Math.Max(0, region.Y - textSize.Height - 4);
                using var background = new SolidBrush(Color.FromArgb(190, 17, 24, 39));
                using var foreground = new SolidBrush(color);
                graphics.FillRectangle(background, region.X, textY, textSize.Width + 8, textSize.Height + 2);
                graphics.DrawString(text, font, foreground, region.X + 4, textY + 1);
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
