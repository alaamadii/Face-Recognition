using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Tests.Models;

public sealed class RecognitionResultTests
{
    [Fact]
    public void Result_CopiesPredictionsAndSampleCopiesBytes()
    {
        byte[] bytes = [1, 2, 3];
        var sample = new NormalizedFaceSample(bytes, 100, 100);
        bytes[0] = 9;
        var predictions = new List<RecognitionPrediction>
        {
            new(new FaceRegion(0, 0, 10, 10), new LbphDistance(12), DisplayLabel.Create("A"), true),
        };
        var result = new RecognitionResult(new PreviewFrame([1], 20, 20), predictions);
        predictions.Clear();

        Assert.Equal(1, sample.PngBytes.Span[0]);
        Assert.Single(result.Predictions);
        Assert.Throws<NotSupportedException>(() =>
            Assert.IsAssignableFrom<IList<RecognitionPrediction>>(result.Predictions).Clear());
    }
}
