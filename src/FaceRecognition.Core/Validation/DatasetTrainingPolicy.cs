using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Validation;

public static class DatasetTrainingPolicy
{
    public static void Validate(IEnumerable<DatasetLabelSummary> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        DatasetLabelSummary[] snapshot = labels.ToArray();
        if (snapshot.Length < 2)
        {
            throw new InvalidOperationException("Training requires at least two labels.");
        }

        if (snapshot.Any(static label => label.SampleCount < 1))
        {
            throw new InvalidOperationException("Every training label requires at least one valid sample.");
        }
    }
}
