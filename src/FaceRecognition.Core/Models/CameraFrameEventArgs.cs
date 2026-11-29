namespace FaceRecognition.Core.Models;

public sealed class CameraFrameEventArgs(PreviewFrame frame) : EventArgs
{
    public PreviewFrame Frame { get; } = frame ?? throw new ArgumentNullException(nameof(frame));
}
