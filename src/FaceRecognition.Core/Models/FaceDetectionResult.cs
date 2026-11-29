namespace FaceRecognition.Core.Models;

/// <summary>A source preview paired with every valid face-like region detected in it.</summary>
public sealed class FaceDetectionResult
{
    public FaceDetectionResult(PreviewFrame frame, IEnumerable<FaceRegion> regions)
    {
        Frame = frame ?? throw new ArgumentNullException(nameof(frame));
        ArgumentNullException.ThrowIfNull(regions);

        FaceRegion[] copiedRegions = regions.ToArray();
        if (copiedRegions.Any(static region => region is null))
        {
            throw new ArgumentException("Detection regions cannot contain null entries.", nameof(regions));
        }

        Regions = Array.AsReadOnly(copiedRegions);
    }

    public PreviewFrame Frame { get; }

    public IReadOnlyList<FaceRegion> Regions { get; }
}
