using FaceRecognition.Core.Models;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Dataset;

internal static class FaceNormalizer
{
    public const int NormalizedWidth = 100;
    public const int NormalizedHeight = 100;

    public static NormalizedFaceSample Normalize(PreviewFrame frame, FaceRegion region)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(region);

        try
        {
            using Mat decoded = Cv2.ImDecode(frame.PngBytes.ToArray(), ImreadModes.Color);
            if (decoded.Empty())
            {
                throw new EnrollmentException(EnrollmentFailureKind.ProcessingFailed, "The source image could not be decoded.");
            }

            using var cropped = new Mat(decoded, new Rect(region.X, region.Y, region.Width, region.Height));
            using var grayscale = new Mat();
            using var resized = new Mat();
            using var equalized = new Mat();
            Cv2.CvtColor(cropped, grayscale, ColorConversionCodes.BGR2GRAY);
            Cv2.Resize(grayscale, resized, new Size(NormalizedWidth, NormalizedHeight), interpolation: InterpolationFlags.Linear);
            Cv2.EqualizeHist(resized, equalized);
            Cv2.ImEncode(".png", equalized, out byte[] pngBytes);
            return new NormalizedFaceSample(pngBytes, NormalizedWidth, NormalizedHeight);
        }
        catch (EnrollmentException)
        {
            throw;
        }
        catch (OpenCVException exception)
        {
            throw new EnrollmentException(EnrollmentFailureKind.ProcessingFailed, "The detected face could not be normalized.", exception);
        }
    }

    public static Mat NormalizeToMat(PreviewFrame frame, FaceRegion region)
    {
        NormalizedFaceSample sample = Normalize(frame, region);
        Mat decoded = Cv2.ImDecode(sample.PngBytes.ToArray(), ImreadModes.Grayscale);
        if (decoded.Empty())
        {
            decoded.Dispose();
            throw new RecognitionException(RecognitionFailureKind.ProcessingFailed, "The normalized face could not be decoded.");
        }

        return decoded;
    }
}
