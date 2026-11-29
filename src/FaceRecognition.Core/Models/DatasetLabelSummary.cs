namespace FaceRecognition.Core.Models;

public sealed record DatasetLabelSummary
{
    public DatasetLabelSummary(string internalId, DisplayLabel displayLabel, int sampleCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(internalId);
        ArgumentOutOfRangeException.ThrowIfNegative(sampleCount);
        InternalId = internalId;
        DisplayLabel = displayLabel ?? throw new ArgumentNullException(nameof(displayLabel));
        SampleCount = sampleCount;
    }

    public string InternalId { get; }

    public DisplayLabel DisplayLabel { get; }

    public int SampleCount { get; }
}
