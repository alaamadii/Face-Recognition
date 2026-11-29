namespace FaceRecognition.Core.Models;

public sealed record TrainingResult
{
    public TrainingResult(int labelCount, int sampleCount)
    {
        if (labelCount < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(labelCount));
        }

        if (sampleCount < labelCount)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleCount));
        }

        LabelCount = labelCount;
        SampleCount = sampleCount;
    }

    public int LabelCount { get; }

    public int SampleCount { get; }
}
