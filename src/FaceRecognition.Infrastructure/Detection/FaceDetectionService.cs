using FaceRecognition.Core.Interfaces;
using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Detection;

public sealed class FaceDetectionService : IFaceDetectionService
{
    private readonly Func<IFaceClassifier> classifierFactory;
    private readonly SemaphoreSlim detectionGate = new(1, 1);
    private IFaceClassifier? classifier;
    private bool disposed;

    public FaceDetectionService(string cascadePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cascadePath);
        string ownedPath = cascadePath;
        classifierFactory = () => OpenCvFaceClassifier.Load(ownedPath);
    }

    internal FaceDetectionService(IFaceClassifier classifier)
    {
        this.classifier = classifier ?? throw new ArgumentNullException(nameof(classifier));
        classifierFactory = () => throw new InvalidOperationException("The supplied classifier was already created.");
    }

    public async Task<FaceDetectionResult> DetectAsync(
        PreviewFrame frame,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frame);
        await detectionGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return await Task.Run(() => Detect(frame, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            detectionGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        await detectionGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            classifier?.Dispose();
            classifier = null;
        }
        finally
        {
            detectionGate.Release();
            detectionGate.Dispose();
        }
    }

    private FaceDetectionResult Detect(PreviewFrame frame, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using Mat decoded = Cv2.ImDecode(frame.PngBytes.ToArray(), ImreadModes.Color);
            if (decoded.Empty())
            {
                throw new FaceDetectionException(
                    FaceDetectionFailureKind.FrameInvalid,
                    "The preview frame could not be decoded.");
            }

            using var grayscale = new Mat();
            using var equalized = new Mat();
            Cv2.CvtColor(decoded, grayscale, ColorConversionCodes.BGR2GRAY);
            Cv2.EqualizeHist(grayscale, equalized);
            cancellationToken.ThrowIfCancellationRequested();

            IFaceClassifier activeClassifier = classifier ??= classifierFactory();
            Rect[] detectedRegions = activeClassifier.Detect(equalized);
            cancellationToken.ThrowIfCancellationRequested();

            var validRegions = new List<FaceRegion>(detectedRegions.Length);
            foreach (Rect region in detectedRegions)
            {
                FaceRegion? clamped = FaceRegion.Clamp(
                    region.X,
                    region.Y,
                    region.Width,
                    region.Height,
                    frame.Width,
                    frame.Height);
                if (clamped is not null)
                {
                    validRegions.Add(clamped);
                }
            }

            return new FaceDetectionResult(frame, validRegions);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (FaceDetectionException)
        {
            throw;
        }
        catch (OpenCVException exception)
        {
            throw new FaceDetectionException(
                FaceDetectionFailureKind.ProcessingFailed,
                "OpenCV could not process the preview frame.",
                exception);
        }
        catch (Exception exception)
        {
            throw new FaceDetectionException(
                FaceDetectionFailureKind.ProcessingFailed,
                "An unexpected face-detection failure occurred.",
                exception);
        }
    }
}
