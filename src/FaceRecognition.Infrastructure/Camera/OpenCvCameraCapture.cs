using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Camera;

internal sealed class OpenCvCameraCapture : ICameraCapture
{
    private readonly VideoCapture capture = new();

    public bool IsOpened => capture.IsOpened();

    public bool Open(int cameraIndex) => capture.Open(cameraIndex, VideoCaptureAPIs.ANY);

    public bool Read(Mat destination) => capture.Read(destination);

    public void Dispose()
    {
        capture.Release();
        capture.Dispose();
    }
}
