namespace FaceRecognition.Core.Models;

public sealed class RecognitionResult
{
    public RecognitionResult(PreviewFrame frame, IEnumerable<RecognitionPrediction> predictions)
    {
        Frame = frame ?? throw new ArgumentNullException(nameof(frame));
        ArgumentNullException.ThrowIfNull(predictions);
        Predictions = Array.AsReadOnly(predictions.ToArray());
    }

    public PreviewFrame Frame { get; }

    public IReadOnlyList<RecognitionPrediction> Predictions { get; }
}
