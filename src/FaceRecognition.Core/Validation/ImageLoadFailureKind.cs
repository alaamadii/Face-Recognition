namespace FaceRecognition.Core.Validation;

public enum ImageLoadFailureKind
{
    NotFound,
    Empty,
    TooLarge,
    UnsupportedFormat,
    InvalidContent,
    AccessDenied,
    IoError,
}
