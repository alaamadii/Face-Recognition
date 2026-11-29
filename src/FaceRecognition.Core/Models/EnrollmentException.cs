namespace FaceRecognition.Core.Models;

public sealed class EnrollmentException : Exception
{
    public EnrollmentException(EnrollmentFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException) => Kind = kind;

    public EnrollmentFailureKind Kind { get; }
}
