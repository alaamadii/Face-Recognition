namespace FaceRecognition.Core.Models;

public sealed class NormalizedFaceSample
{
    private readonly byte[] pngBytes;

    public NormalizedFaceSample(ReadOnlySpan<byte> pngBytes, int width, int height)
    {
        if (pngBytes.IsEmpty)
        {
            throw new ArgumentException("Normalized sample data cannot be empty.", nameof(pngBytes));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        this.pngBytes = pngBytes.ToArray();
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlyMemory<byte> PngBytes => pngBytes;
}
