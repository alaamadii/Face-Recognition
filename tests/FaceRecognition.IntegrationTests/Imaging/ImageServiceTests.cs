using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;
using FaceRecognition.Infrastructure.Imaging;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Imaging;

public sealed class ImageServiceTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        $"FaceRecognition.ImageTests.{Guid.NewGuid():N}");
    private readonly ImageService service = new();

    public ImageServiceTests()
    {
        Directory.CreateDirectory(temporaryDirectory);
    }

    [Theory]
    [InlineData(".jpg")]
    [InlineData(".png")]
    [InlineData(".bmp")]
    public async Task LoadAsync_DecodesSupportedSyntheticImage(string extension)
    {
        string path = Path.Combine(temporaryDirectory, $"synthetic{extension}");
        await File.WriteAllBytesAsync(path, CreateSyntheticImage(extension));

        PreviewFrame frame = await service.LoadAsync(path);

        Assert.Equal(40, frame.Width);
        Assert.Equal(24, frame.Height);
        Assert.True(frame.PngBytes.Length > 8);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, frame.PngBytes.Span[..4].ToArray());
    }

    [Fact]
    public async Task LoadAsync_RejectsMissingFile()
    {
        ImageLoadException error = await Assert.ThrowsAsync<ImageLoadException>(
            () => service.LoadAsync(Path.Combine(temporaryDirectory, "missing.png")));

        Assert.Equal(ImageLoadFailureKind.NotFound, error.Kind);
    }

    [Fact]
    public async Task LoadAsync_RejectsEmptyFile()
    {
        string path = Path.Combine(temporaryDirectory, "empty.png");
        await File.WriteAllBytesAsync(path, []);

        ImageLoadException error = await Assert.ThrowsAsync<ImageLoadException>(() => service.LoadAsync(path));

        Assert.Equal(ImageLoadFailureKind.Empty, error.Kind);
    }

    [Fact]
    public async Task LoadAsync_RejectsUnsupportedExtension()
    {
        string path = Path.Combine(temporaryDirectory, "image.gif");
        await File.WriteAllBytesAsync(path, [1, 2, 3]);

        ImageLoadException error = await Assert.ThrowsAsync<ImageLoadException>(() => service.LoadAsync(path));

        Assert.Equal(ImageLoadFailureKind.UnsupportedFormat, error.Kind);
    }

    [Fact]
    public async Task LoadAsync_RejectsCorruptImageContent()
    {
        string path = Path.Combine(temporaryDirectory, "corrupt.png");
        await File.WriteAllBytesAsync(path, [1, 2, 3, 4]);

        ImageLoadException error = await Assert.ThrowsAsync<ImageLoadException>(() => service.LoadAsync(path));

        Assert.Equal(ImageLoadFailureKind.InvalidContent, error.Kind);
    }

    [Fact]
    public async Task LoadAsync_RejectsOversizedFileBeforeReadingIt()
    {
        string path = Path.Combine(temporaryDirectory, "large.png");
        await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.SetLength(ImageInputPolicy.MaximumFileSizeBytes + 1);
        }

        ImageLoadException error = await Assert.ThrowsAsync<ImageLoadException>(() => service.LoadAsync(path));

        Assert.Equal(ImageLoadFailureKind.TooLarge, error.Kind);
    }

    public void Dispose()
    {
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static byte[] CreateSyntheticImage(string extension)
    {
        using var image = new Mat(rows: 24, cols: 40, MatType.CV_8UC3, new Scalar(240, 180, 80));
        Cv2.Rectangle(image, new Rect(4, 4, 12, 10), new Scalar(20, 40, 220), thickness: -1);
        Cv2.ImEncode(extension, image, out byte[] encoded);
        return encoded;
    }
}
