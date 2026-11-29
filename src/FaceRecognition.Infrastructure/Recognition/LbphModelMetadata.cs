namespace FaceRecognition.Infrastructure.Recognition;

internal sealed record LbphModelMetadata(
    int SchemaVersion,
    int NormalizedWidth,
    int NormalizedHeight,
    double UnknownDistanceThreshold,
    List<LbphLabelMapping> Labels);

internal sealed record LbphLabelMapping(int NumericId, string InternalId, string DisplayName);
