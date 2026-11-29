using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Interfaces;

public interface ICameraService : IAsyncDisposable
{
    event EventHandler<CameraFrameEventArgs>? FrameReady;

    event EventHandler<CameraFaultedEventArgs>? Faulted;

    bool IsRunning { get; }

    Task StartAsync(int cameraIndex, CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}
