using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Tests.Models;

public sealed class FaceRegionTests
{
    [Fact]
    public void Constructor_RejectsInvalidCoordinatesAndDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaceRegion(-1, 0, 10, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaceRegion(0, -1, 10, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaceRegion(0, 0, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaceRegion(0, 0, 10, 0));
    }

    [Fact]
    public void Clamp_ReturnsIntersectionWithImageBounds()
    {
        FaceRegion? region = FaceRegion.Clamp(
            x: -5,
            y: 5,
            width: 20,
            height: 30,
            imageWidth: 15,
            imageHeight: 25);

        Assert.Equal(new FaceRegion(0, 5, 15, 20), region);
    }

    [Theory]
    [InlineData(20, 0, 10, 10)]
    [InlineData(0, 20, 10, 10)]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, 10, -1)]
    [InlineData(2147483646, 0, 10, 10)]
    public void Clamp_DiscardsEmptyOrNonIntersectingRegions(int x, int y, int width, int height)
    {
        FaceRegion? region = FaceRegion.Clamp(x, y, width, height, imageWidth: 20, imageHeight: 20);

        Assert.Null(region);
    }

    [Fact]
    public void Clamp_RejectsInvalidImageDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FaceRegion.Clamp(0, 0, 1, 1, imageWidth: 0, imageHeight: 10));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FaceRegion.Clamp(0, 0, 1, 1, imageWidth: 10, imageHeight: 0));
    }
}
