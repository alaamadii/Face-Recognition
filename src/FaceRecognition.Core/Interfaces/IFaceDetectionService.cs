using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Interfaces;

public interface IFaceDetectionService : IAsyncDisposable
{
    Task<FaceDetectionResult> DetectAsync(
        PreviewFrame frame,
        CancellationToken cancellationToken = default);
}
