namespace FaceRecognition.Core.Models;

public enum DatasetFailureKind
{
    DuplicateLabel,
    LabelNotFound,
    MetadataCorrupt,
    InsufficientData,
    OperationInProgress,
    StorageFailure,
}
