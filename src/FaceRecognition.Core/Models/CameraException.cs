namespace FaceRecognition.Core.Models;

public sealed class CameraException : Exception
{
    public CameraException(CameraFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public CameraFailureKind Kind { get; }
}
