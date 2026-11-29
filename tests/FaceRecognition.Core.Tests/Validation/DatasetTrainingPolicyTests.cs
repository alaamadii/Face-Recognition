using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;

namespace FaceRecognition.Core.Tests.Validation;

public sealed class DatasetTrainingPolicyTests
{
    [Fact]
    public void Validate_AcceptsTwoLabelsWithSamples()
    {
        DatasetTrainingPolicy.Validate(
        [
            new DatasetLabelSummary(Guid.NewGuid().ToString("N"), DisplayLabel.Create("A"), 1),
            new DatasetLabelSummary(Guid.NewGuid().ToString("N"), DisplayLabel.Create("B"), 2),
        ]);
    }

    [Fact]
    public void Validate_RejectsTooFewLabelsOrEmptyLabel()
    {
        Assert.Throws<InvalidOperationException>(() => DatasetTrainingPolicy.Validate(
        [
            new DatasetLabelSummary(Guid.NewGuid().ToString("N"), DisplayLabel.Create("A"), 1),
        ]));
        Assert.Throws<InvalidOperationException>(() => DatasetTrainingPolicy.Validate(
        [
            new DatasetLabelSummary(Guid.NewGuid().ToString("N"), DisplayLabel.Create("A"), 1),
            new DatasetLabelSummary(Guid.NewGuid().ToString("N"), DisplayLabel.Create("B"), 0),
        ]));
    }
}
