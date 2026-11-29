using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;
using FaceRecognition.Infrastructure.Dataset;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Dataset;

public sealed class EnrollmentServiceTests
{
    [Fact]
    public async Task PrepareAsync_RejectsZeroAndMultipleFaces()
    {
        PreviewFrame frame = CreateFrame();
        var noFace = new EnrollmentService(new FakeDetectionService([]));
        var multiple = new EnrollmentService(new FakeDetectionService(
        [
            new FaceRegion(0, 0, 40, 40),
            new FaceRegion(40, 0, 40, 40),
        ]));

        EnrollmentException noFaceError = await Assert.ThrowsAsync<EnrollmentException>(
            () => noFace.PrepareAsync(frame));
        EnrollmentException multipleError = await Assert.ThrowsAsync<EnrollmentException>(
            () => multiple.PrepareAsync(frame));

        Assert.Equal(EnrollmentFailureKind.NoFace, noFaceError.Kind);
        Assert.Equal(EnrollmentFailureKind.MultipleFaces, multipleError.Kind);
    }

    [Fact]
    public async Task PrepareAsync_ReturnsNormalizedGrayscalePng()
    {
        PreviewFrame frame = CreateFrame();
        var service = new EnrollmentService(new FakeDetectionService([new FaceRegion(10, 5, 60, 50)]));

        NormalizedFaceSample sample = await service.PrepareAsync(frame);
        using Mat decoded = Cv2.ImDecode(sample.PngBytes.ToArray(), ImreadModes.Unchanged);

        Assert.Equal(100, sample.Width);
        Assert.Equal(100, sample.Height);
        Assert.Equal(1, decoded.Channels());
    }

    private static PreviewFrame CreateFrame()
    {
        using var image = new Mat(60, 80, MatType.CV_8UC3, new Scalar(80, 140, 220));
        Cv2.Rectangle(image, new Rect(10, 5, 60, 50), new Scalar(200, 40, 40), -1);
        Cv2.ImEncode(".png", image, out byte[] bytes);
        return new PreviewFrame(bytes, 80, 60);
    }

    private sealed class FakeDetectionService(IReadOnlyList<FaceRegion> regions) : IFaceDetectionService
    {
        public Task<FaceDetectionResult> DetectAsync(PreviewFrame frame, CancellationToken cancellationToken = default) =>
            Task.FromResult(new FaceDetectionResult(frame, regions));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
