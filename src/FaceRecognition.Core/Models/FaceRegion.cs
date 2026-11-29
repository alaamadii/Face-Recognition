namespace FaceRecognition.Core.Models;

/// <summary>A validated face-like region expressed in source-image pixels.</summary>
public sealed record FaceRegion
{
    public FaceRegion(int x, int y, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public int X { get; }

    public int Y { get; }

    public int Width { get; }

    public int Height { get; }

    public static FaceRegion? Clamp(
        int x,
        int y,
        int width,
        int height,
        int imageWidth,
        int imageHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(imageWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(imageHeight);

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        int left = Math.Max(0, x);
        int top = Math.Max(0, y);
        long right = Math.Min((long)imageWidth, (long)x + width);
        long bottom = Math.Min((long)imageHeight, (long)y + height);

        if (right <= left || bottom <= top)
        {
            return null;
        }

        return new FaceRegion(left, top, checked((int)(right - left)), checked((int)(bottom - top)));
    }
}
