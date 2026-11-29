namespace FaceRecognition.Core.Models;

public enum RecognitionFailureKind
{
    ModelUnavailable,
    ModelInvalid,
    LabelMappingMissing,
    ProcessingFailed,
}
