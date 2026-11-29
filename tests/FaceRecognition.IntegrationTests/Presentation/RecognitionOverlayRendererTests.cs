using System.Drawing;
using FaceRecognition.App.Presentation;
using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Presentation;

public sealed class RecognitionOverlayRendererTests
{
    [Fact]
    public void CreateBitmap_RendersKnownAndUnknownPredictions()
    {
        PreviewFrame frame = CreateFrame();
        var result = new RecognitionResult(
            frame,
            [
                new RecognitionPrediction(
                    new FaceRegion(5, 20, 25, 25),
                    new LbphDistance(12.5),
                    DisplayLabel.Create("A"),
                    true),
                new RecognitionPrediction(
                    new FaceRegion(45, 20, 25, 25),
                    new LbphDistance(90),
                    null,
                    false),
            ]);

        using var bitmap = RecognitionOverlayRenderer.CreateBitmap(result);

        Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(5, 20).ToArgb());
        Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(45, 20).ToArgb());
    }

    private static PreviewFrame CreateFrame()
    {
        using var image = new Mat(80, 80, MatType.CV_8UC3, new Scalar(255, 255, 255));
        Cv2.ImEncode(".png", image, out byte[] bytes);
        return new PreviewFrame(bytes, 80, 80);
    }
}
