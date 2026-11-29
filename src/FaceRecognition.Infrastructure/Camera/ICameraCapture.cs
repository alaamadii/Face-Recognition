using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Camera;

internal interface ICameraCapture : IDisposable
{
    bool IsOpened { get; }

    bool Open(int cameraIndex);

    bool Read(Mat destination);
}
