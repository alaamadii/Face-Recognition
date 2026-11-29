namespace FaceRecognition.Core.Models;

public sealed record DisplayLabel
{
    public const int MaximumLength = 80;

    private DisplayLabel(string value) => Value = value;

    public string Value { get; }

    public static DisplayLabel Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string normalized = value.Trim();

        if (normalized.Length is 0 or > MaximumLength)
        {
            throw new ArgumentException($"A display label must contain 1 to {MaximumLength} characters.", nameof(value));
        }

        if (normalized.Any(char.IsControl))
        {
            throw new ArgumentException("A display label cannot contain control characters.", nameof(value));
        }

        return new DisplayLabel(normalized);
    }

    public override string ToString() => Value;
}
