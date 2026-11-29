using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Tests.Models;

public sealed class PreviewFrameTests
{
    [Fact]
    public void Constructor_CopiesPayloadAndRetainsDimensions()
    {
        byte[] source = [1, 2, 3];

        var frame = new PreviewFrame(source, width: 32, height: 24);
        source[0] = 99;

        Assert.Equal(32, frame.Width);
        Assert.Equal(24, frame.Height);
        Assert.Equal(new byte[] { 1, 2, 3 }, frame.PngBytes.ToArray());
    }

    [Fact]
    public void Constructor_RejectsInvalidPayloadOrDimensions()
    {
        Assert.Throws<ArgumentException>(() => new PreviewFrame([], 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PreviewFrame([1], 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PreviewFrame([1], 1, 0));
    }
}
