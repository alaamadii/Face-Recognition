namespace FaceRecognition.Core.Models;

public sealed class RecognitionException : Exception
{
    public RecognitionException(RecognitionFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException) => Kind = kind;

    public RecognitionFailureKind Kind { get; }
}
