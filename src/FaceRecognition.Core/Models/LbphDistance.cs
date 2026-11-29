namespace FaceRecognition.Core.Models;

public readonly record struct LbphDistance
{
    public LbphDistance(double value)
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "LBPH distance must be finite and non-negative.");
        }

        Value = value;
    }

    public double Value { get; }
}
