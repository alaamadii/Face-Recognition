using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Detection;

internal interface IFaceClassifier : IDisposable
{
    Rect[] Detect(Mat grayscaleImage);
}
