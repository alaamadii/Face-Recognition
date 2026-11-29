using System.Drawing;
using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Presentation;

public sealed class FaceOverlayRendererTests
{
    [Fact]
    public void CreateBitmap_DrawsEveryRegionOnIndependentPresentationCopy()
    {
        PreviewFrame frame = CreateWhiteFrame(width: 60, height: 40);
        var result = new FaceDetectionResult(
            frame,
            [new FaceRegion(5, 5, 15, 15), new FaceRegion(35, 10, 15, 20)]);

        using var bitmap = FaceOverlayRenderer.CreateBitmap(result);

        Assert.Equal(60, bitmap.Width);
        Assert.Equal(40, bitmap.Height);
        Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(5, 5).ToArgb());
        Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(35, 10).ToArgb());
        Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(27, 20).ToArgb());
    }

    private static PreviewFrame CreateWhiteFrame(int width, int height)
    {
        using var image = new Mat(height, width, MatType.CV_8UC3, new Scalar(255, 255, 255));
        Cv2.ImEncode(".png", image, out byte[] pngBytes);
        return new PreviewFrame(pngBytes, width, height);
    }
}
