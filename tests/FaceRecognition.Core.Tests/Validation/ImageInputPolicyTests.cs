using FaceRecognition.Core.Validation;

namespace FaceRecognition.Core.Tests.Validation;

public sealed class ImageInputPolicyTests
{
    [Theory]
    [InlineData(".jpg")]
    [InlineData("jpeg")]
    [InlineData(".PNG")]
    [InlineData("bmp")]
    public void Validate_AcceptsSupportedFormats(string extension)
    {
        ImageInputPolicy.Validate(extension, fileSizeBytes: 128);
    }

    [Fact]
    public void Validate_RejectsUnsupportedFormat()
    {
        ImageLoadException error = Assert.Throws<ImageLoadException>(
            () => ImageInputPolicy.Validate(".gif", fileSizeBytes: 128));

        Assert.Equal(ImageLoadFailureKind.UnsupportedFormat, error.Kind);
    }

    [Fact]
    public void Validate_RejectsEmptyFile()
    {
        ImageLoadException error = Assert.Throws<ImageLoadException>(
            () => ImageInputPolicy.Validate(".png", fileSizeBytes: 0));

        Assert.Equal(ImageLoadFailureKind.Empty, error.Kind);
    }

    [Fact]
    public void Validate_RejectsOversizedFile()
    {
        ImageLoadException error = Assert.Throws<ImageLoadException>(
            () => ImageInputPolicy.Validate(".png", ImageInputPolicy.MaximumFileSizeBytes + 1));

        Assert.Equal(ImageLoadFailureKind.TooLarge, error.Kind);
    }
}
