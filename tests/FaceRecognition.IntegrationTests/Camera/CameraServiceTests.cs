using FaceRecognition.Core.Models;
using FaceRecognition.Infrastructure.Camera;
using OpenCvSharp;

namespace FaceRecognition.IntegrationTests.Camera;

public sealed class CameraServiceTests
{
    [Fact]
    public async Task StartAndStop_PublishesFrameAndDisposesCapture()
    {
        var capture = FakeCameraCapture.WithFrames();
        await using var service = new CameraService(new FakeCameraCaptureFactory(capture));
        var frameReceived = new TaskCompletionSource<PreviewFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.FrameReady += (_, args) => frameReceived.TrySetResult(args.Frame);

        await service.StartAsync(cameraIndex: 0);
        PreviewFrame frame = await frameReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync();
        await service.StopAsync();

        Assert.Equal(8, frame.Width);
        Assert.Equal(6, frame.Height);
        Assert.False(service.IsRunning);
        Assert.True(capture.Disposed);
    }

    [Fact]
    public async Task RepeatedSessions_CreateAndDisposeSeparateCaptures()
    {
        var first = FakeCameraCapture.WithFrames();
        var second = FakeCameraCapture.WithFrames();
        await using var service = new CameraService(new FakeCameraCaptureFactory(first, second));

        await service.StartAsync(cameraIndex: 0);
        await service.StopAsync();
        await service.StartAsync(cameraIndex: 0);
        await service.StopAsync();

        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }

    [Fact]
    public async Task OpenFailure_ThrowsAndDisposesCapture()
    {
        var capture = FakeCameraCapture.WithOpenFailure();
        await using var service = new CameraService(new FakeCameraCaptureFactory(capture));

        CameraException error = await Assert.ThrowsAsync<CameraException>(
            () => service.StartAsync(cameraIndex: 0));

        Assert.Equal(CameraFailureKind.OpenFailed, error.Kind);
        Assert.True(capture.Disposed);
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task NegativeCameraIndex_IsReportedWithoutCreatingCapture()
    {
        await using var service = new CameraService(new FakeCameraCaptureFactory());

        CameraException error = await Assert.ThrowsAsync<CameraException>(() => service.StartAsync(cameraIndex: -1));

        Assert.Equal(CameraFailureKind.InvalidIndex, error.Kind);
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task FrameReadFailure_RaisesFaultAndReleasesCapture()
    {
        var capture = FakeCameraCapture.WithReadFailure();
        await using var service = new CameraService(new FakeCameraCaptureFactory(capture));
        var faulted = new TaskCompletionSource<CameraException>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.Faulted += (_, args) => faulted.TrySetResult(args.Exception);

        await service.StartAsync(cameraIndex: 0);
        CameraException error = await faulted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync();

        Assert.Equal(CameraFailureKind.FrameReadFailed, error.Kind);
        Assert.True(capture.Disposed);
    }

    [Fact]
    public async Task StartWhileRunning_IsRejected()
    {
        var capture = FakeCameraCapture.WithFrames();
        await using var service = new CameraService(new FakeCameraCaptureFactory(capture));

        await service.StartAsync(cameraIndex: 0);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartAsync(cameraIndex: 0));
        await service.StopAsync();
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotentAndRejectsLaterStart()
    {
        var capture = FakeCameraCapture.WithFrames();
        var service = new CameraService(new FakeCameraCaptureFactory(capture));
        await service.StartAsync(cameraIndex: 0);

        await service.DisposeAsync();
        await service.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => service.StartAsync(cameraIndex: 0));
        Assert.Equal(1, capture.DisposeCount);
        Assert.False(service.IsRunning);
    }

    private sealed class FakeCameraCaptureFactory(params ICameraCapture[] captures) : ICameraCaptureFactory
    {
        private readonly Queue<ICameraCapture> captures = new(captures);

        public ICameraCapture Create() => captures.Dequeue();
    }

    private sealed class FakeCameraCapture(bool opens, bool readsFrames) : ICameraCapture
    {
        public bool Disposed { get; private set; }

        public int DisposeCount { get; private set; }

        public bool IsOpened { get; private set; }

        public static FakeCameraCapture WithFrames() => new(opens: true, readsFrames: true);

        public static FakeCameraCapture WithOpenFailure() => new(opens: false, readsFrames: false);

        public static FakeCameraCapture WithReadFailure() => new(opens: true, readsFrames: false);

        public bool Open(int cameraIndex)
        {
            IsOpened = opens;
            return opens;
        }

        public bool Read(Mat destination)
        {
            if (!readsFrames)
            {
                return false;
            }

            destination.Create(rows: 6, cols: 8, MatType.CV_8UC3);
            destination.SetTo(new Scalar(32, 64, 96));
            return true;
        }

        public void Dispose()
        {
            DisposeCount++;
            Disposed = true;
            IsOpened = false;
        }
    }
}
