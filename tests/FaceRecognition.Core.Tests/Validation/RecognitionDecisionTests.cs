using FaceRecognition.Core.Models;
using FaceRecognition.Core.Validation;

namespace FaceRecognition.Core.Tests.Validation;

public sealed class RecognitionDecisionTests
{
    private static readonly FaceRegion Region = new(1, 2, 30, 30);
    private static readonly DisplayLabel Label = DisplayLabel.Create("Gönüllü");

    [Theory]
    [InlineData(0)]
    [InlineData(70)]
    public void Decide_ReturnsKnownAtOrBelowThreshold(double value)
    {
        RecognitionPrediction prediction = RecognitionDecision.Decide(
            Region,
            Label,
            new LbphDistance(value),
            new LbphDistance(70));

        Assert.True(prediction.IsKnown);
        Assert.Equal(Label, prediction.DisplayLabel);
    }

    [Fact]
    public void Decide_ReturnsUnknownAboveThreshold()
    {
        RecognitionPrediction prediction = RecognitionDecision.Decide(
            Region,
            Label,
            new LbphDistance(70.01),
            new LbphDistance(70));

        Assert.False(prediction.IsKnown);
        Assert.Null(prediction.DisplayLabel);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Distance_RejectsInvalidValues(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LbphDistance(value));
    }
}
