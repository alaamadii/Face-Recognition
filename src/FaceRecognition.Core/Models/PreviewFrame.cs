namespace FaceRecognition.Core.Models;

/// <summary>
/// Managed, immutable PNG payload used to transfer preview images without
/// exposing UI or native computer-vision types across layer boundaries.
/// </summary>
public sealed class PreviewFrame
{
    private readonly byte[] pngBytes;

    public PreviewFrame(ReadOnlySpan<byte> pngBytes, int width, int height)
    {
        if (pngBytes.IsEmpty)
        {
            throw new ArgumentException("Preview data cannot be empty.", nameof(pngBytes));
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
