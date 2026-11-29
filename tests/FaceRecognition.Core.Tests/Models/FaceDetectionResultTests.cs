using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Tests.Models;

public sealed class FaceDetectionResultTests
{
    [Fact]
    public void Constructor_CopiesRegionsIntoReadOnlyCollection()
    {
        var source = new List<FaceRegion> { new(1, 2, 3, 4) };
        var frame = new PreviewFrame([1], width: 10, height: 10);

        var result = new FaceDetectionResult(frame, source);
        source.Add(new FaceRegion(5, 5, 2, 2));

        FaceRegion onlyRegion = Assert.Single(result.Regions);
        Assert.Equal(new FaceRegion(1, 2, 3, 4), onlyRegion);
        IList<FaceRegion> mutableView = Assert.IsAssignableFrom<IList<FaceRegion>>(result.Regions);
        Assert.Throws<NotSupportedException>(() => mutableView.Add(new FaceRegion(0, 0, 1, 1)));
    }

    [Fact]
    public void Constructor_RejectsNullArguments()
    {
        var frame = new PreviewFrame([1], width: 1, height: 1);

        Assert.Throws<ArgumentNullException>(() => new FaceDetectionResult(null!, []));
        Assert.Throws<ArgumentNullException>(() => new FaceDetectionResult(frame, null!));
    }
}
