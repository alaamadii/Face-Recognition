using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;

namespace FaceRecognition.Infrastructure.Dataset;

public sealed class EnrollmentService(IFaceDetectionService detectionService)
{
    private readonly IFaceDetectionService detectionService = detectionService
        ?? throw new ArgumentNullException(nameof(detectionService));

    public async Task<NormalizedFaceSample> PrepareAsync(
        PreviewFrame frame,
        CancellationToken cancellationToken = default)
    {
        FaceDetectionResult detection = await detectionService.DetectAsync(frame, cancellationToken).ConfigureAwait(false);
        if (detection.Regions.Count == 0)
        {
            throw new EnrollmentException(EnrollmentFailureKind.NoFace, "No face-like region was found in the selected sample.");
        }

        if (detection.Regions.Count > 1)
        {
            throw new EnrollmentException(EnrollmentFailureKind.MultipleFaces, "Enrollment samples must contain exactly one face-like region.");
        }

        return await Task.Run(
            () => FaceNormalizer.Normalize(frame, detection.Regions[0]),
            cancellationToken).ConfigureAwait(false);
    }
}
