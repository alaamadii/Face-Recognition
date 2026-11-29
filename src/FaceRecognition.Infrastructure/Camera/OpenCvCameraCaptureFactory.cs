namespace FaceRecognition.Infrastructure.Camera;

internal sealed class OpenCvCameraCaptureFactory : ICameraCaptureFactory
{
    public ICameraCapture Create() => new OpenCvCameraCapture();
}
