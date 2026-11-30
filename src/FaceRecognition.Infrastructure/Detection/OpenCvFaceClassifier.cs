using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Detection;

internal sealed class OpenCvFaceClassifier : IFaceClassifier
{
    internal const double ScaleFactor = 1.1;
    internal const int MinimumNeighbors = 5;
    internal const int MinimumFaceSizePixels = 30;

    private readonly CascadeClassifier classifier;
    private int disposed;

    private OpenCvFaceClassifier(CascadeClassifier classifier)
    {
        this.classifier = classifier;
    }

    public static OpenCvFaceClassifier Load(string cascadePath)
    {
        if (!File.Exists(cascadePath))
        {
            throw new FaceDetectionException(
                FaceDetectionFailureKind.CascadeMissing,
                "The configured Haar cascade could not be found.");
        }

        var classifier = new CascadeClassifier();
        try
        {
            if (!classifier.Load(cascadePath) || classifier.Empty())
            {
                throw new FaceDetectionException(
                    FaceDetectionFailureKind.CascadeInvalid,
                    "The configured Haar cascade is invalid or empty.");
            }

            return new OpenCvFaceClassifier(classifier);
        }
        catch (FaceDetectionException)
        {
            classifier.Dispose();
            throw;
        }
        catch (Exception exception) when (exception is OpenCVException or IOException or UnauthorizedAccessException)
        {
            classifier.Dispose();
            throw new FaceDetectionException(
                FaceDetectionFailureKind.CascadeInvalid,
                "The configured Haar cascade could not be loaded.",
                exception);
        }
    }

    public Rect[] Detect(Mat grayscaleImage) => classifier.DetectMultiScale(
        grayscaleImage,
        scaleFactor: ScaleFactor,
        minNeighbors: MinimumNeighbors,
        flags: HaarDetectionTypes.ScaleImage,
        minSize: new Size(MinimumFaceSizePixels, MinimumFaceSizePixels));

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 0)
        {
            classifier.Dispose();
        }
    }
}
