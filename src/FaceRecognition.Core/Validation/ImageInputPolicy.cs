namespace FaceRecognition.Core.Validation;

public static class ImageInputPolicy
{
    public const long MaximumFileSizeBytes = 25L * 1024 * 1024;

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bmp",
        ".jpeg",
        ".jpg",
        ".png",
    };

    public static void Validate(string extension, long fileSizeBytes)
    {
        string normalizedExtension = NormalizeExtension(extension);

        if (!SupportedExtensions.Contains(normalizedExtension))
        {
            throw new ImageLoadException(
                ImageLoadFailureKind.UnsupportedFormat,
                "Only JPEG, PNG, and BMP image formats are supported.");
        }

        if (fileSizeBytes <= 0)
        {
            throw new ImageLoadException(ImageLoadFailureKind.Empty, "The selected image is empty.");
        }

        if (fileSizeBytes > MaximumFileSizeBytes)
        {
            throw new ImageLoadException(
                ImageLoadFailureKind.TooLarge,
                $"The selected image exceeds the {MaximumFileSizeBytes}-byte limit.");
        }
    }

    private static string NormalizeExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        string trimmed = extension.Trim();
        return trimmed.StartsWith('.') ? trimmed : $".{trimmed}";
    }
}
