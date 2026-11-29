namespace FaceRecognition.Core.Models;

public sealed class DatasetException : Exception
{
    public DatasetException(DatasetFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException) => Kind = kind;

    public DatasetFailureKind Kind { get; }
}
