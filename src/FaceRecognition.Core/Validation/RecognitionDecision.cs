using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Validation;

public static class RecognitionDecision
{
    public static RecognitionPrediction Decide(
        FaceRegion region,
        DisplayLabel candidate,
        LbphDistance distance,
        LbphDistance unknownThreshold) =>
        distance.Value <= unknownThreshold.Value
            ? new RecognitionPrediction(region, distance, candidate, isKnown: true)
            : new RecognitionPrediction(region, distance, displayLabel: null, isKnown: false);
}
