namespace FaceRecognition.Core.Validation;

public sealed class ImageLoadException : Exception
{
    public ImageLoadException(ImageLoadFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public ImageLoadFailureKind Kind { get; }
}
