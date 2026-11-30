using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Camera;

internal sealed class OpenCvCameraCapture : ICameraCapture
{
    private readonly VideoCapture capture = new();
    private int disposed;

    public bool IsOpened => capture.IsOpened();

    public bool Open(int cameraIndex) => capture.Open(cameraIndex, VideoCaptureAPIs.ANY);

    public bool Read(Mat destination) => capture.Read(destination);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        capture.Release();
        capture.Dispose();
    }
}
