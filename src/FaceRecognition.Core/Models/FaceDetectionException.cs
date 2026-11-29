namespace FaceRecognition.Core.Models;

public sealed class FaceDetectionException : Exception
{
    public FaceDetectionException(
        FaceDetectionFailureKind kind,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public FaceDetectionFailureKind Kind { get; }
}
