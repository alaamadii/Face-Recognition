namespace FaceRecognition.Core.Models;

public sealed class CameraFaultedEventArgs(CameraException exception) : EventArgs
{
    public CameraException Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
}
