namespace FaceRecognition.Core.Models;

public sealed record RecognitionPrediction
{
    public RecognitionPrediction(
        FaceRegion region,
        LbphDistance distance,
        DisplayLabel? displayLabel,
        bool isKnown)
    {
        Region = region ?? throw new ArgumentNullException(nameof(region));
        if (isKnown && displayLabel is null)
        {
            throw new ArgumentException("A known prediction requires a display label.", nameof(displayLabel));
        }

        if (!isKnown && displayLabel is not null)
        {
            throw new ArgumentException("An unknown prediction cannot carry a display label.", nameof(displayLabel));
        }

        Distance = distance;
        DisplayLabel = displayLabel;
        IsKnown = isKnown;
    }

    public FaceRegion Region { get; }

    public LbphDistance Distance { get; }

    public DisplayLabel? DisplayLabel { get; }

    public bool IsKnown { get; }
}
