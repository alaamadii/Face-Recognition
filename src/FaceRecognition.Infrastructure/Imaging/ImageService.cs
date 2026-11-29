using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Imaging;

public sealed class ImageService
{
    public async Task<PreviewFrame> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var file = new FileInfo(filePath);
        try
        {
            if (!file.Exists)
            {
                throw new ImageLoadException(ImageLoadFailureKind.NotFound, "The selected image does not exist.");
            }

            ImageInputPolicy.Validate(file.Extension, file.Length);
        }
        catch (ImageLoadException)
        {
            throw;
        }
        catch (UnauthorizedAccessException exception)
        {
            throw CreateAccessDeniedException(exception);
        }
        catch (IOException exception)
        {
            throw CreateIoException(exception);
        }

        byte[] imageBytes;
        try
        {
            imageBytes = await File.ReadAllBytesAsync(file.FullName, cancellationToken).ConfigureAwait(false);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw CreateAccessDeniedException(exception);
        }
        catch (IOException exception)
        {
            throw CreateIoException(exception);
        }

        ImageInputPolicy.Validate(file.Extension, imageBytes.LongLength);
        return await Task.Run(() => Decode(imageBytes), cancellationToken).ConfigureAwait(false);
    }

    private static ImageLoadException CreateAccessDeniedException(Exception innerException) => new(
        ImageLoadFailureKind.AccessDenied,
        "Access to the selected image was denied.",
        innerException);

    private static ImageLoadException CreateIoException(Exception innerException) => new(
        ImageLoadFailureKind.IoError,
        "The selected image could not be read.",
        innerException);

    private static PreviewFrame Decode(byte[] imageBytes)
    {
        try
        {
            using Mat decoded = Cv2.ImDecode(imageBytes, ImreadModes.Color);
            if (decoded.Empty())
            {
                throw new ImageLoadException(
                    ImageLoadFailureKind.InvalidContent,
                    "The selected file does not contain a valid image.");
            }

            Cv2.ImEncode(".png", decoded, out byte[] pngBytes);
            return new PreviewFrame(pngBytes, decoded.Width, decoded.Height);
        }
        catch (ImageLoadException)
        {
            throw;
        }
        catch (OpenCVException exception)
        {
            throw new ImageLoadException(
                ImageLoadFailureKind.InvalidContent,
                "The selected file could not be decoded as an image.",
                exception);
        }
    }
}
