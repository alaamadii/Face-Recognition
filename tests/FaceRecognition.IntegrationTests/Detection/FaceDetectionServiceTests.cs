using System.Security.Cryptography;
using FaceRecognition.Core.Models;
using FaceRecognition.Infrastructure.Detection;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Detection;

public sealed class FaceDetectionServiceTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        $"FaceRecognition.DetectionTests.{Guid.NewGuid():N}");

    public FaceDetectionServiceTests()
    {
        Directory.CreateDirectory(temporaryDirectory);
    }

    [Fact]
    public async Task DetectAsync_ReturnsEveryValidRegionClampedToFrameBounds()
    {
        var classifier = new FakeFaceClassifier(
            new Rect(5, 6, 20, 21),
            new Rect(-5, 4, 10, 10),
            new Rect(95, 70, 20, 20),
            new Rect(120, 0, 10, 10),
            new Rect(0, 0, 0, 10));
        await using var service = new FaceDetectionService(classifier);

        FaceDetectionResult result = await service.DetectAsync(CreateFrame(width: 100, height: 80));

        Assert.Equal(
            [
                new FaceRegion(5, 6, 20, 21),
                new FaceRegion(0, 4, 5, 10),
                new FaceRegion(95, 70, 5, 10),
            ],
            result.Regions);
        Assert.Equal(1, classifier.ObservedChannelCount);
        Assert.Equal(new Size(100, 80), classifier.ObservedSize);
    }

    [Fact]
    public async Task DetectAsync_ReportsMissingCascade()
    {
        string missingPath = Path.Combine(temporaryDirectory, "missing.xml");
        await using var service = new FaceDetectionService(missingPath);

        FaceDetectionException error = await Assert.ThrowsAsync<FaceDetectionException>(
            () => service.DetectAsync(CreateFrame()));

        Assert.Equal(FaceDetectionFailureKind.CascadeMissing, error.Kind);
    }

    [Fact]
    public async Task DetectAsync_ReportsInvalidCascade()
    {
        string invalidPath = Path.Combine(temporaryDirectory, "invalid.xml");
        await File.WriteAllTextAsync(invalidPath, "<not-a-cascade />");
        await using var service = new FaceDetectionService(invalidPath);

        FaceDetectionException error = await Assert.ThrowsAsync<FaceDetectionException>(
            () => service.DetectAsync(CreateFrame()));

        Assert.Equal(FaceDetectionFailureKind.CascadeInvalid, error.Kind);
    }

    [Fact]
    public async Task DetectAsync_OfficialCascadeLoadsAndRejectsGeneratedNoFaceImage()
    {
        string cascadePath = Path.Combine(
            AppContext.BaseDirectory,
            "assets",
            "models",
            "haarcascade_frontalface_default.xml");
        await using var service = new FaceDetectionService(cascadePath);

        FaceDetectionResult result = await service.DetectAsync(CreateFrame(width: 160, height: 160));

        Assert.Empty(result.Regions);
    }

    [Fact]
    public async Task OfficialCascade_MatchesReviewedSha256()
    {
        string cascadePath = Path.Combine(
            AppContext.BaseDirectory,
            "assets",
            "models",
            "haarcascade_frontalface_default.xml");

        byte[] contents = await File.ReadAllBytesAsync(cascadePath);
        string checksum = Convert.ToHexString(SHA256.HashData(contents));

        Assert.Equal("0F7D4527844EB514D4A4948E822DA90FBB16A34A0BBBBC6ADC6498747A5AAFB0", checksum);
    }

    [Fact]
    public async Task DetectAsync_HonorsPreCancelledToken()
    {
        var classifier = new FakeFaceClassifier();
        await using var service = new FaceDetectionService(classifier);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.DetectAsync(CreateFrame(), cancellation.Token));

        Assert.Equal(0, classifier.CallCount);
    }

    [Fact]
    public async Task DisposeAsync_DisposesClassifierAndRejectsFurtherDetection()
    {
        var classifier = new FakeFaceClassifier();
        var service = new FaceDetectionService(classifier);

        await service.DisposeAsync();
        await service.DisposeAsync();

        Assert.True(classifier.Disposed);
        Assert.Equal(1, classifier.DisposeCount);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => service.DetectAsync(CreateFrame()));
    }

    public void Dispose()
    {
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static PreviewFrame CreateFrame(int width = 64, int height = 48)
    {
        using var image = new Mat(height, width, MatType.CV_8UC3, new Scalar(127, 127, 127));
        Cv2.ImEncode(".png", image, out byte[] pngBytes);
        return new PreviewFrame(pngBytes, width, height);
    }

    private sealed class FakeFaceClassifier(params Rect[] detectedRegions) : IFaceClassifier
    {
        public int CallCount { get; private set; }

        public bool Disposed { get; private set; }

        public int DisposeCount { get; private set; }

        public int ObservedChannelCount { get; private set; }

        public Size ObservedSize { get; private set; }

        public Rect[] Detect(Mat grayscaleImage)
        {
            CallCount++;
            ObservedChannelCount = grayscaleImage.Channels();
            ObservedSize = grayscaleImage.Size();
            return detectedRegions;
        }

        public void Dispose()
        {
            DisposeCount++;
            Disposed = true;
        }
    }
}
